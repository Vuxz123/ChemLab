using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// The models have one gray material. This gives every piece of them the material that it is made of.
    /// </summary>
    public static class LabModelPainter
    {
        public const string ModelFolder = "Assets/Plugins/Lab/";

        private const string MeshFolder = "Assets/com/ethnicthv/assets/mesh/lab/";
        private const float CentimetersPerMeter = 100;

        // Vertices closer than this, in centimeters, belong to the same piece.
        private const float Weld = 0.005f;

        /// <summary>
        /// A triangle of a model, in centimeters.
        /// </summary>
        private readonly struct Face
        {
            public readonly string Part;
            public readonly bool IsLight;
            public readonly Bounds Piece;
            public readonly Vector3 Center;

            public Face(string part, bool isLight, Bounds piece, Vector3 center)
            {
                Part = part;
                IsLight = isLight;
                Piece = piece;
                Center = center;
            }
        }

        private static readonly Dictionary<string, Func<Face, string>> Colors = new()
        {
            { "machine_hot_plate", PaintHotPlate },
            { "heating_equipment_bunsen_burner_003", PaintBurner },
            { "heating_equipment_iron_stand", face => face.Piece.min.y < -4 ? "LabPlastic" : "LabSteel" },
            { "machine_microscope", PaintMicroscope },
            { "machine_centrifuge", PaintCentrifuge },
            { "machine_electronic_scale", PaintElectronicScale },
            { "machine_desiccator", face => face.Part.Contains("mesh") ? "LabSteel" : "LabGlass" },
            { "heating_equipment_clay_triangle", _ => "LabPorcelain" },
            { "heating_equipment_crucible", _ => "LabPorcelain" },
            { "heating_equipment_forceps", _ => "LabSteel" },
            { "clamp_ring_clamp", _ => "LabSteel" },
            { "clamp_titration_clamp_004", _ => "LabSteel" },
            { "funnel_buret", face => face.Part.EndsWith("knob") ? "LabAccent" : "LabGlass" },
            { "funnel_seperatory_funnel", face => face.Part.EndsWith("knob") ? "LabAccent" : "LabGlass" },
            { "funnel_b_chner_funnel", _ => "LabGlass" },
            { "misc_scoopula", _ => "LabSteel" },
            { "heating_equipment_electronic_thermometer", PaintThermometer },
            { "misc_scale", face => face.Part == "misc_scale" && face.Piece.min.y < -5 ? "LabDoorWood" : "LabBrass" },
            { "misc_wash_bottle", face => face.Part.Contains("straw") ? "LabRed" : "LabMachine" },
            { "bottle_test_tube_rack", _ => "LabWood" },
            { "dish_evaporating_dish", _ => "LabPorcelain" },
            { "ppe_lab_gown", _ => "LabCloth" },
            { "ppe_fire_extinguisher_clamp", PaintExtinguisher }
        };

        /// <summary>
        /// Join the parts of a model to one mesh in centimeters, with one material for each of its submeshes. Its
        /// texture coordinates are in meters.
        /// </summary>
        public static (Mesh Mesh, Material[] Materials) Paint(string modelName)
        {
            return Paint(modelName, modelName, _ => true, Vector3.zero);
        }

        /// <summary>
        /// Paint only some parts of a model, so that they can move.
        /// </summary>
        /// <param name="modelName"> The model that has the parts </param>
        /// <param name="meshName"> The name for the new mesh </param>
        /// <param name="isWanted"> Which parts, by name </param>
        /// <param name="pivot"> What the parts turn around, in centimeters </param>
        public static (Mesh Mesh, Material[] Materials) Paint(string modelName, string meshName, Predicate<string> isWanted,
            Vector3 pivot)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + modelName + ".fbx");
            if (asset == null) throw new FileNotFoundException("There is no model with this name", modelName);

            var paint = GetColors(modelName);
            var (vertices, normals, coordinates) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>());
            var triangles = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
            foreach (var filter in asset.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || !isWanted(filter.name)) continue;
                var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
                var toModel = filter.transform.localToWorldMatrix;
                var partVertices = filter.sharedMesh.vertices.Select(vertex => toModel.MultiplyPoint3x4(vertex)).ToArray();
                var partNormals = filter.sharedMesh.normals.Select(normal => toModel.MultiplyVector(normal).normalized).ToArray();
                var pieces = FindPieces(partVertices, filter.sharedMesh.triangles);
                for (var submesh = 0; submesh < filter.sharedMesh.subMeshCount; submesh++)
                {
                    var isLight = !materials[submesh].name.StartsWith("Solid");
                    var corners = filter.sharedMesh.GetTriangles(submesh);
                    for (var i = 0; i < corners.Length; i += 3)
                    {
                        var points = corners.Skip(i).Take(3).Select(corner => partVertices[corner]).ToArray();
                        var center = (points[0] + points[1] + points[2]) / 3;
                        var name = paint(new Face(filter.name, isLight, pieces[corners[i]], center));
                        if (name == null) continue;
                        if (!triangles.TryGetValue(name, out var list)) triangles[name] = list = new List<int>();
                        var direction = Vector3.Cross(points[1] - points[0], points[2] - points[0]);
                        for (var corner = 0; corner < 3; corner++)
                        {
                            list.Add(vertices.Count);
                            vertices.Add(points[corner] - pivot);
                            normals.Add(partNormals[corners[i + corner]]);
                            coordinates.Add(Project(points[corner], direction) / CentimetersPerMeter);
                        }
                    }
                }
            }

            var mesh = new Mesh { name = meshName, subMeshCount = triangles.Count };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, coordinates);
            foreach (var (list, submesh) in triangles.Values.Select((list, index) => (list, index)))
                mesh.SetTriangles(list, submesh);
            mesh.RecalculateBounds();
            mesh.Optimize();
            return (SaveMesh(mesh), triangles.Keys.Select(LabMaterials.Get).ToArray());
        }

        /// <summary>
        /// Find the parts of a model by name, with the point that each turns around.
        /// </summary>
        public static IEnumerable<(string Name, Vector3 Pivot)> FindParts(string modelName, Predicate<string> isWanted)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + modelName + ".fbx").GetComponentsInChildren<MeshFilter>()
                .Where(filter => filter.sharedMesh != null && isWanted(filter.name))
                .Select(filter => (filter.name, filter.transform.position));
        }

        /// <summary>
        /// Texture coordinates, seen from the side that the surface looks at.
        /// </summary>
        public static Vector2 Project(Vector3 point, Vector3 normal)
        {
            var (x, y, z) = (Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
            if (y >= x && y >= z) return new Vector2(point.x, point.z);
            return x >= z ? new Vector2(point.z, point.y) : new Vector2(point.x, point.y);
        }

        /// <summary>
        /// Save it over the last one, so that prefabs keep their mesh.
        /// </summary>
        public static Mesh SaveMesh(Mesh mesh)
        {
            Directory.CreateDirectory(MeshFolder);
            var path = MeshFolder + mesh.name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, saved);
            UnityEngine.Object.DestroyImmediate(mesh);
            return saved;
        }

        private static Func<Face, string> GetColors(string modelName)
        {
            if (Colors.TryGetValue(modelName, out var paint)) return paint;
            if (modelName.StartsWith("counter_")) return PaintCounter;
            if (modelName.StartsWith("cabinet_")) return _ => "LabWood";
            throw new ArgumentException("There are no colors for this model", modelName);
        }

        private static string PaintHotPlate(Face face)
        {
            //Note: the display covers the lamps at the left
            if (face.IsLight) return face.Piece.center.x < 0 ? null : "LabLight";
            if (face.Part != "machine_hot_plate" || face.Piece.size.x < 5) return "LabPlastic";
            if (face.Piece.max.y < 0) return "LabRubber";
            return face.Piece.min.y > 9 ? "LabSteel" : "LabMachine";
        }

        private static string PaintBurner(Face face)
        {
            if (face.Piece.max.y < 2) return "LabPlastic";
            return face.Piece.size.y > 4 ? "LabSteel" : "LabBrass";
        }

        private static string PaintMicroscope(Face face)
        {
            if (face.Part.EndsWith("nosepiece")) return "LabSteel";
            if (face.Part == "machine_microscope_") return "LabPlastic";
            if (face.Part.EndsWith("eye_piece")) return face.Piece.min.y > 25 ? "LabPlastic" : "LabMachine";
            return face.Piece.min.y > 5 && face.Piece.max.y < 11 ? "LabPlastic" : "LabMachine";
        }

        private static string PaintCentrifuge(Face face)
        {
            if (face.Part.EndsWith("lid")) return "LabAccent";
            //Note: the tubes of the model would always fill the rotor
            if (face.Part.EndsWith("chamber")) return IsCentrifugeTube(face.Piece) ? null : "LabSteel";
            return face.Piece.size.x < 9 ? "LabPlastic" : "LabMachine";
        }

        private static bool IsCentrifugeTube(Bounds piece)
        {
            return piece.size.x < 4 && new Vector2(piece.center.x, piece.center.z).magnitude > 1;
        }

        private static string PaintThermometer(Face face)
        {
            if (face.Piece.max.y < -9) return "LabSteel";
            return face.Piece.size.y < 2 ? "LabPaper" : "LabRed";
        }

        private static string PaintElectronicScale(Face face)
        {
            if (face.Part.EndsWith("platform")) return "LabSteel";
            return face.Piece.size.x < 9 ? "LabPlastic" : "LabMachine";
        }

        private static string PaintExtinguisher(Face face)
        {
            return face.Piece.size.y > 50 ? "LabRed" : "LabPlastic";
        }

        private static string PaintCounter(Face face)
        {
            if (face.Part.Contains("faucet")) return "LabSteel";
            // Doors and drawers, with their handles
            if (face.Part.Contains("door")) return face.Piece.min.z < -36 ? "LabSteel" : "LabFront";
            if (face.Part.Contains("shelf."))
            {
                if (face.Piece.size.y < 3) return "LabSteel";
                return face.Center.z < -29 ? "LabFront" : "LabWood";
            }

            if (face.Part.Contains("Cube")) return "LabMachine";
            if (face.Piece.size.x < 20) return "LabSteel";
            if (face.Center.y > 30.5f) return "LabCountertop";
            var isBasin = face.Part.EndsWith("sink") && face.Center.y > 16 && Mathf.Abs(face.Center.x) < 28 &&
                          Mathf.Abs(face.Center.z) < 28;
            return isBasin ? "LabSteel" : "LabWood";
        }

        /// <summary>
        /// Find for every vertex the size of the piece that it belongs to: what is connected with it by triangles.
        /// </summary>
        private static Bounds[] FindPieces(Vector3[] vertices, int[] triangles)
        {
            var places = new Dictionary<Vector3Int, int>();
            var ids = vertices.Select(vertex =>
            {
                var place = Vector3Int.RoundToInt(vertex / Weld);
                if (!places.TryGetValue(place, out var id)) places[place] = id = places.Count;
                return id;
            }).ToArray();

            var parents = Enumerable.Range(0, places.Count).ToArray();
            int FindRoot(int id)
            {
                while (parents[id] != id) id = parents[id] = parents[parents[id]];
                return id;
            }

            for (var i = 0; i < triangles.Length; i += 3)
            {
                parents[FindRoot(ids[triangles[i]])] = FindRoot(ids[triangles[i + 1]]);
                parents[FindRoot(ids[triangles[i]])] = FindRoot(ids[triangles[i + 2]]);
            }

            var bounds = new Dictionary<int, Bounds>();
            for (var i = 0; i < vertices.Length; i++)
            {
                var root = FindRoot(ids[i]);
                if (!bounds.TryGetValue(root, out var piece)) piece = new Bounds(vertices[i], Vector3.zero);
                piece.Encapsulate(vertices[i]);
                bounds[root] = piece;
            }

            return ids.Select(id => bounds[FindRoot(id)]).ToArray();
        }
    }
}
