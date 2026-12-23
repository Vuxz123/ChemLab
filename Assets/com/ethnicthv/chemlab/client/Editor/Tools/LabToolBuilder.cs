using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.plugin;
using com.ethnicthv.chemlab.client.game.util;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.VFX;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Makes the prefabs of the laboratory tools from the 3D models. Add a line to <see cref="Containers"/> for
    /// another container and run it again: its inside and its volume come from the model.
    /// </summary>
    public static class LabToolBuilder
    {
        public const string ToolFolder = "Assets/com/ethnicthv/assets/game/tools/";

        // The models are in centimeters.
        public const float Scale = 0.15f;

        private const string MeshFolder = "Assets/com/ethnicthv/assets/mesh/";
        private const string EffectFolder = "Assets/com/ethnicthv/assets/vfx/";
        internal const string ToolLayer = "Draggable";
        private const float CubicCentimetersPerLiter = 1000;

        internal const int LiquidOrder = 1;
        private const int BubbleOrder = 2;
        internal const int GlassOrder = 3;
        private const int FlameOrder = 4;
        private const int TextOrder = 5;

        public static readonly (string Name, string Model)[] Containers =
        {
            ("Beaker", "bottle_glassware_beaker_large"),
            ("Erlenmeyer Flask", "bottle_glassware_erlenmeyer_flask_large"),
            ("Florence Flask", "bottle_glassware_florence_flask_large"),
            ("Round Bottom Flask", "bottle_glassware_round_bottom_flask_large"),
            ("Filtering Flask", "bottle_glassware_filtering_flask_large"),
            ("Volumetric Flask", "bottle_glassware_volumetric_flask_large"),
            ("Graduated Cylinder", "bottle_glassware_graduated_cylinder_large_base"),
            ("Reagent Bottle", "bottle_glassware_reagent_bottle_large"),
            ("Boiling Tube", "bottle_glassware_boiling_tube_large"),
            ("Test Tube", "bottle_glassware_test_tube_large"),
        };

        [MenuItem("Tools/Chemlab/Build Lab Tools")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ToolFolder);
            LabMaterials.BuildAll();
            foreach (var (name, model) in Containers) Save(name, visual => AddContainer(visual, model));
            Save("Hot Plate", AddHotPlate);
            Save("Bunsen Burner", AddBurner);
            Save("Evaporating Dish", visual => AddDish(visual, AddPaintedModel(visual, "dish_evaporating_dish")));
            Save("Watch Glass", visual => AddDish(visual,
                AddModel(visual, "dish_watch_glass", _ => true, _ => LabMaterials.Get("LabGlass"))[0]));
            AssetDatabase.SaveAssets();
        }

        private static void Save(string name, Action<GameObject> addParts)
        {
            SavePrefab(ToolFolder + name + ".prefab", name, root =>
            {
                //Note: draw the transparent parts of a tool together, so that they do not mix with the tool behind it
                root.AddComponent<SortingGroup>();
                var visual = AddChild(root, "Visual");
                addParts(visual);
                Set(visual.AddComponent<StorablePlugin>(), "storageTexKey", name);
                foreach (var part in root.GetComponentsInChildren<Transform>(true))
                    part.gameObject.layer = LayerMask.NameToLayer(ToolLayer);
            });
        }

        internal static void SavePrefab(string path, string name, Action<GameObject> addParts)
        {
            var root = new GameObject(name);
            try
            {
                addParts(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void AddContainer(GameObject visual, string modelName)
        {
            //Note: the caps of the bottles are left out, because gas leaves through the mouth
            var model = AddModel(visual, modelName, part => !part.name.Contains("_cap"), GetGlassMaterial);
            var glass = model.Find(part => part.sharedMaterial.name == "LabGlass");
            var shape = Bake(visual, glass);

            var liquid = AddChild(visual, "Liquid").AddComponent<MeshFilter>();
            AddRenderer(liquid.gameObject, LiquidOrder, LabMaterials.Get("LabLiquid"));
            liquid.gameObject.SetActive(false);
            var vessel = visual.AddComponent<Vessel>();
            vessel.Setup(shape, liquid, LabMaterials.Get("GasTube"));

            var bubbles = AddEffect(visual, "Bubble", BubbleOrder);
            var fire = AddEffect(visual, "BurnGas", FlameOrder);
            PlaceFlame(fire, shape.Top, 8 * shape.GetSmallestRadius(shape.Top));

            var bottle = visual.AddComponent<BottleBehaviour>();
            Set(bottle, "heatConductivity", 1f);
            Set(bottle, "maxVolume", GetCapacity(shape));
            Set(bottle, "vessel", vessel);
            Set(bottle, "bubbles", bubbles);

            var burner = visual.AddComponent<ChemicalTubeBurnerPlugin>();
            Set(burner, "bottleBehaviour", bottle);
            Set(burner, "fireEffect", fire);
            AddName(visual);
        }

        private static void AddHotPlate(GameObject visual)
        {
            var body = AddPaintedModel(visual, "machine_hot_plate");

            var bounds = visual.GetComponent<BoxCollider>();
            var position = AddChild(visual, "HeatablePos").transform;
            position.localPosition = new Vector3(0, FindTop(visual, body), 0);

            var text = AddText(visual, "Mode", 4);
            text.color = Color.black;
            text.transform.localPosition = new Vector3(-0.24f * bounds.size.x, 0.34f * bounds.size.y, bounds.center.z - bounds.size.z / 2 - 0.05f);

            var heater = visual.AddComponent<HeaterBehaviour>();
            Set(heater, "heatModeText", text);
            Set(heater, "onOffIndicator", body);
            Set(heater, "onOffMaterial", Array.IndexOf(body.sharedMaterials, LabMaterials.Get("LabLight")));
            Set(heater, "heatablePosition", position);
        }

        private static void AddBurner(GameObject visual)
        {
            AddPaintedModel(visual, "heating_equipment_bunsen_burner_003");
            var flame = AddEffect(visual, "BurnGas", FlameOrder);
            PlaceFlame(flame, visual.GetComponent<BoxCollider>().size.y, 3);
            flame.SetVector4("Color", Vector4.one);
            visual.AddComponent<IgnitorBehaviour>();
        }

        private static void AddDish(GameObject visual, MeshRenderer body)
        {
            var shape = Bake(visual, body);
            var heap = AddChild(visual, "Solid");
            heap.AddComponent<MeshFilter>().sharedMesh = GetHeap();
            AddRenderer(heap, LiquidOrder, LabMaterials.Get("LabPowder"));
            var radius = 0.75f * shape.GetSmallestRadius(shape.Top);
            heap.transform.localPosition = Vector3.up * (shape.Bottom + 0.35f * (shape.Top - shape.Bottom));
            heap.transform.localScale = new Vector3(radius, 0.8f * radius, radius);

            Set(visual.AddComponent<SolidHolderBehaviour>(), "solidRenderer", heap.GetComponent<Renderer>());
            AddName(visual);
        }

        /// <summary>
        /// Stand the model on the table, and put a collider around it.
        /// </summary>
        internal static List<MeshRenderer> AddModel(GameObject visual, string modelName, Predicate<Transform> isWanted,
            Func<Material, Material> getMaterial)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(LabModelPainter.ModelFolder + modelName + ".fbx");
            if (asset == null) throw new FileNotFoundException("There is no model with this name", modelName);

            var model = AddChild(visual, "Model").transform;
            var parts = new List<MeshRenderer>();
            foreach (var filter in asset.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || !isWanted(filter.transform)) continue;
                var part = AddChild(model.gameObject, filter.name);
                part.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                part.transform.localScale = filter.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                parts.Add(AddRenderer(part, GlassOrder,
                    filter.GetComponent<MeshRenderer>().sharedMaterials.Select(getMaterial).ToArray()));
            }

            StandOnTable(visual, model, parts);
            return parts;
        }

        private static MeshRenderer AddPaintedModel(GameObject visual, string modelName)
        {
            var (mesh, materials) = LabModelPainter.Paint(modelName);
            var model = AddChild(visual, "Model");
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = AddRenderer(model, GlassOrder, materials);
            StandOnTable(visual, model.transform, new List<MeshRenderer> { renderer });
            return renderer;
        }

        private static void StandOnTable(GameObject visual, Transform model, List<MeshRenderer> parts)
        {
            model.localScale = Vector3.one * Scale;
            model.localPosition = Vector3.down * GetBounds(parts).min.y;

            var bounds = GetBounds(parts);
            var collider = visual.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
        }

        private static Bounds GetBounds(List<MeshRenderer> parts)
        {
            var bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            return bounds;
        }

        internal static VesselShape Bake(GameObject visual, MeshRenderer glass)
        {
            var (vertices, triangles) = ReadMesh(visual, glass);
            return VesselBaker.Bake(vertices, triangles);
        }

        private static (Vector3[] Vertices, int[] Triangles) ReadMesh(GameObject visual, MeshRenderer part)
        {
            var mesh = part.GetComponent<MeshFilter>().sharedMesh;
            var toVisual = visual.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
            return (mesh.vertices.Select(vertex => toVisual.MultiplyPoint3x4(vertex)).ToArray(), mesh.triangles);
        }

        private static float FindTop(GameObject visual, MeshRenderer plate)
        {
            var (vertices, triangles) = ReadMesh(visual, plate);
            return VesselBaker.FindFloor(vertices, triangles);
        }

        private static float GetCapacity(VesselShape shape)
        {
            var liters = Vessel.FullPart * shape.Volume / (Scale * Scale * Scale) / CubicCentimetersPerLiter;
            //Note: two digits are enough
            var digit = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(liters)) - 1);
            return Mathf.Round(liters / digit) * digit;
        }

        private static void PlaceFlame(VisualEffect flame, float height, float size)
        {
            size = Mathf.Clamp(size, 1.5f, 4f);
            flame.transform.localScale = Vector3.one * size;
            //Note: the picture of the flame starts above the middle of the effect
            flame.transform.localPosition = Vector3.up * (height - 0.2f * size);
        }

        private static VisualEffect AddEffect(GameObject visual, string name, int order)
        {
            var effect = AddChild(visual, $"VFX({name})").AddComponent<VisualEffect>();
            effect.visualEffectAsset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(EffectFolder + name + ".vfx");
            effect.GetComponent<Renderer>().sortingOrder = order;
            return effect;
        }

        private static void AddName(GameObject visual)
        {
            var text = AddText(visual, "Name", 5);
            text.color = Color.white;
            var collider = visual.GetComponent<BoxCollider>();
            text.transform.localPosition = Vector3.up * (collider.size.y + 0.4f);
            text.gameObject.AddComponent<AwayFaceCameraSprite>();
            Set(visual.AddComponent<NamePlugin>(), "nameText", text);
        }

        internal static TextMeshPro AddText(GameObject visual, string name, float size)
        {
            var text = AddChild(visual, name).AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = new Vector2(10, 1);
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = size;
            text.sortingOrder = TextOrder;
            return text;
        }

        internal static MeshRenderer AddRenderer(GameObject part, int order, params Material[] materials)
        {
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.sortingOrder = order;
            if (materials.Any(material => material.renderQueue >= (int)RenderQueue.Transparent))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static Material GetGlassMaterial(Material original)
        {
            return LabMaterials.Get(original.name.Contains("25%") ? "LabGlass" : "LabSolid");
        }

        private static Mesh GetHeap()
        {
            const string path = MeshFolder + "SolidHeap.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = SolidHeap.Create();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        internal static GameObject AddChild(GameObject parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        internal static void Set(Component component, string field, object value)
        {
            var serialized = new SerializedObject(component);
            var property = serialized.FindProperty(field) ??
                           throw new MissingFieldException(component.GetType().Name, field);
            property.boxedValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
