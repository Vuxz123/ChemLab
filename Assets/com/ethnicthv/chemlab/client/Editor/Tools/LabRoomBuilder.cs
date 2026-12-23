using System.IO;
using System.Linq;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.room;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Makes the prefab of the room: walls, benches, cabinets for tools and for substances. The top of the tables is at
    /// height zero, and 15 units are one meter, as for the tools.
    /// </summary>
    public static class LabRoomBuilder
    {
        public const string RoomFolder = "Assets/com/ethnicthv/assets/game/room/";
        public const string RoomPath = RoomFolder + "Lab Room.prefab";

        private const string JarPath = RoomFolder + "Substance Jar.prefab";
        private const string TableLayer = "Table";
        private const float Scale = LabToolBuilder.Scale;
        private const float UnitsPerMeter = 100 * Scale;

        // The inside of the room
        private const float Left = -42;
        private const float Right = 42;
        private const float Front = -36;
        private const float Back = 34;
        private const float Ceiling = 31.5f;
        private const float WallThickness = 2;

        // Of the furniture models, in centimeters
        private const float CounterWidth = 62.022f;
        private const float CounterBack = 39.6f;
        private const float CabinetBack = 31;
        private const float CounterMiddle = (CounterBack - 36.4f) / 2;

        private const float CabinetHeight = 12;
        private const int JarsPerShelf = 4;

        // The free places in the models: the middle of the surface and the size of the room above it, in centimeters
        private static readonly (Vector3 Position, Vector3 Size)[] CabinetPlaces =
        {
            (new Vector3(0, -29.1f, 15.5f), new Vector3(57, 57, 26))
        };

        private static readonly (Vector3 Position, Vector3 Size)[] DividedCabinetPlaces =
        {
            (new Vector3(0, -29.1f, 15.5f), new Vector3(57, 35, 26)),
            (new Vector3(0, 8.1f, 15.5f), new Vector3(57, 20, 26))
        };

        private static readonly (Vector3 Position, Vector3 Size)[] CounterPlaces =
        {
            (new Vector3(0, 2, -0.5f), new Vector3(57, 27, 54))
        };

        private static float Step => CounterWidth * Scale;

        private static float _floor;

        [MenuItem("Tools/Chemlab/Build Lab Room")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(RoomFolder);
            LabMaterials.BuildAll();
            LabToolBuilder.SavePrefab(JarPath, "Substance Jar", AddJar);

            var counter = LabModelPainter.Paint("counter_counter").Mesh.bounds;
            _floor = -counter.size.y * Scale;
            LabToolBuilder.SavePrefab(RoomPath, "Lab Room", AddRoom);
            AssetDatabase.SaveAssets();
        }

        private static void AddRoom(GameObject room)
        {
            AddStructure(LabToolBuilder.AddChild(room, "Structure"));
            var furniture = LabToolBuilder.AddChild(room, "Furniture");
            AddBench(furniture);
            AddToolWall(furniture);
            AddMachineWall(furniture);
            AddSubstanceWall(furniture, room);
            AddEntrance(furniture);
            foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
        }

        private static void AddStructure(GameObject parent)
        {
            var (width, depth, height) = (Right - Left, Back - Front, Ceiling - _floor);
            var middle = new Vector3((Left + Right) / 2, (Ceiling + _floor) / 2, (Front + Back) / 2);
            const float half = WallThickness / 2;
            AddBox(parent, "Floor", "LabFloor", new Vector3(middle.x, _floor - half, middle.z), new Vector3(width, WallThickness, depth));
            AddBox(parent, "Ceiling", "LabCeiling", new Vector3(middle.x, Ceiling + half, middle.z), new Vector3(width, WallThickness, depth));
            AddBox(parent, "Back Wall", "LabWall", new Vector3(middle.x, middle.y, Back + half), new Vector3(width, height, WallThickness));
            AddBox(parent, "Front Wall", "LabWall", new Vector3(middle.x, middle.y, Front - half), new Vector3(width, height, WallThickness));
            AddBox(parent, "Left Wall", "LabWall", new Vector3(Left - half, middle.y, middle.z), new Vector3(WallThickness, height, depth));
            AddBox(parent, "Right Wall", "LabWall", new Vector3(Right + half, middle.y, middle.z), new Vector3(WallThickness, height, depth));
            for (var i = 0; i < 4; i++)
            {
                var place = new Vector3(i % 2 == 0 ? -16 : 16, Ceiling - 0.2f, i < 2 ? -16 : 12);
                AddBox(parent, "Lamp", "LabLamp", place, new Vector3(18, 0.4f, 4));
            }
        }

        // In the middle of the room, where the experiments are done
        private static void AddBench(GameObject parent)
        {
            var models = new[] { "counter_counter_3_shelves", "counter_counter", "counter_counter", "counter_counter_3_shelves" };
            for (var i = 0; i < models.Length; i++)
                AddCounter(parent, models[i], new Vector3((i - 1.5f) * Step, 0, 0), 0);
            AddShelf(parent, "Bench", new Vector3(0, 0, CounterMiddle * Scale), 0, new Vector3(4 * Step - 1, 12, 11), false);
        }

        // At the left, cabinets to put tools away
        private static void AddToolWall(GameObject parent)
        {
            var counters = new[] { "counter_counter_3_shelves", "counter_counter_2_shelves", "counter_counter_2_shelves", "counter_counter_4_shelves" };
            var x = Left + CounterBack * Scale;
            for (var i = 0; i < counters.Length; i++)
            {
                var z = -16 + i * Step;
                var counter = AddCounter(parent, counters[i], new Vector3(x, 0, z), -90);
                if (counters[i] == "counter_counter_2_shelves") AddPlaces(counter, CounterPlaces);
                AddToolCabinet(parent, i % 2 == 0, new Vector3(Left + CabinetBack * Scale, CabinetHeight, z), -90);
            }

            AddSign(parent, "TOOLS", new Vector3(Left + CabinetBack * Scale, CabinetHeight + 6.2f, -16 + 1.5f * Step), -90);
        }

        // At the right, machines in front of a window
        private static void AddMachineWall(GameObject parent)
        {
            var counters = new[] { "counter_counter", "counter_counter_3_shelves", "counter_counter_4_shelves", "counter_counter_top_outlet" };
            var x = Right - CounterBack * Scale;
            for (var i = 0; i < counters.Length; i++)
                AddCounter(parent, counters[i], new Vector3(x, 0, -16 + i * Step), 90);

            AddModel(parent, "machine_microscope", new Vector3(x, 0, -17), 90);
            AddModel(parent, "machine_electronic_scale", new Vector3(x, 0, -10.5f), 90);
            AddModel(parent, "misc_scale", new Vector3(x + 1, 0, -2.5f), 90);
            AddModel(parent, "machine_centrifuge", new Vector3(x, 0, 5), 90);
            AddModel(parent, "machine_desiccator", new Vector3(x + 1, 0, 12), 90);

            var window = new Vector3(Right, 15, -2);
            AddBox(parent, "Window", "LabSky", window + Vector3.left * 0.1f, new Vector3(0.2f, 13, 26));
            foreach (var side in new[] { -1, 1 })
            {
                AddBox(parent, "Window Frame", "LabFront", window + new Vector3(-0.3f, 6.5f * side, 0), new Vector3(0.6f, 0.8f, 26.8f));
                AddBox(parent, "Window Frame", "LabFront", window + new Vector3(-0.3f, 0, 13 * side), new Vector3(0.6f, 13, 0.8f));
            }

            AddBox(parent, "Window Frame", "LabFront", window + Vector3.left * 0.3f, new Vector3(0.6f, 13, 0.6f));
        }

        // At the back, cabinets with substances
        private static void AddSubstanceWall(GameObject parent, GameObject room)
        {
            var counters = new[]
            {
                "counter_counter_3_shelves", "counter_counter", "counter_counter_sink", "counter_counter_3_shelves",
                "counter_counter_3_shelves", "counter_counter", "counter_counter_4_shelves", "counter_counter_3_shelves"
            };
            var store = LabToolBuilder.AddChild(room, "Substances").AddComponent<SubstanceStore>();
            var spots = LabToolBuilder.AddChild(store.gameObject, "Spots");
            var z = Back - CounterBack * Scale;
            for (var i = 0; i < counters.Length; i++)
            {
                var x = (i - 3.5f) * Step;
                AddCounter(parent, counters[i], new Vector3(x, 0, z), 0);
                var place = new Vector3(x, CabinetHeight, Back - CabinetBack * Scale);
                if (i < 2 || i > 5) AddToolCabinet(parent, i % 2 == 0, place, 0);
                else AddSubstanceCabinet(parent, store, spots, place);
            }

            var side = AddShelf(parent, "Counter", new Vector3(0, 0, z + CounterMiddle * Scale), 0, new Vector3(2 * Step - 1, 6, 10), false);
            Set(store, "jarPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(JarPath));
            Set(store, "spots", spots.transform.Cast<Transform>().OrderByDescending(spot => spot.position.y > CabinetHeight)
                .ThenBy(spot => spot.position.x).ToArray());
            Set(store, "counters", new[] { side });
            AddSign(parent, "SUBSTANCES", new Vector3(0, CabinetHeight + 6.2f, Back - CabinetBack * Scale), 0);
            AddModel(parent, "misc_wash_bottle", new Vector3(-8, 0, z + 3.5f), 0);
            AddModel(parent, "bottle_test_tube_rack", new Vector3(-24, 0, z + 2), 0);
            AddModel(parent, "heating_equipment_iron_stand", new Vector3(26, 0, z + 2), 0);
        }

        private static void AddEntrance(GameObject parent)
        {
            AddBox(parent, "Door", "LabDoorWood", new Vector3(-20, _floor + 15.5f, Front + 0.3f), new Vector3(14, 31, 0.6f));
            AddBox(parent, "Door Handle", "LabSteel", new Vector3(-14.5f, _floor + 15, Front + 0.9f), new Vector3(1.6f, 0.4f, 0.8f));
            AddModel(parent, "ppe_lab_gown", new Vector3(8, 0, Front + 0.6f), 180, false);
            AddBox(parent, "Coat Rail", "LabDoorWood", new Vector3(8, 19.8f, Front + 0.4f), new Vector3(14, 1, 0.8f));
            AddModel(parent, "ppe_fire_extinguisher_clamp", new Vector3(20, -4, Front + 1.4f), 180);
        }

        private static GameObject AddCounter(GameObject parent, string model, Vector3 position, float angle)
        {
            position.y = _floor;
            return AddModel(parent, model, position, angle);
        }

        private static void AddToolCabinet(GameObject parent, bool isDivided, Vector3 position, float angle)
        {
            var cabinet = AddCabinet(parent, isDivided ? "cabinet_cabinet_two_shelves" : "cabinet_cabinet", position, angle);
            AddPlaces(cabinet, isDivided ? DividedCabinetPlaces : CabinetPlaces);
        }

        private static void AddSubstanceCabinet(GameObject parent, SubstanceStore store, GameObject spots, Vector3 position)
        {
            var cabinet = AddCabinet(parent, "cabinet_cabinet_two_shelves", position, 0);
            Set(cabinet.AddComponent<SubstanceCabinet>(), "store", store);
            foreach (var (place, size) in DividedCabinetPlaces)
            for (var i = 0; i < JarsPerShelf; i++)
            {
                var across = ((i + 0.5f) / JarsPerShelf - 0.5f) * size.x;
                //Note: at the front, where the labels are easy to read
                var spot = place + new Vector3(across, 0, -6);
                LabToolBuilder.AddChild(spots, "Spot").transform.position = position + spot * Scale;
            }
        }

        private static GameObject AddCabinet(GameObject parent, string model, Vector3 middle, float angle)
        {
            return AddModel(parent, model, middle + Vector3.down * CabinetBack * Scale, angle);
        }

        /// <summary>
        /// Put a model with its lowest point at this position.
        /// </summary>
        private static GameObject AddModel(GameObject parent, string model, Vector3 position, float angle, bool isSolid = true)
        {
            var (mesh, materials) = LabModelPainter.Paint(model);
            var item = LabToolBuilder.AddChild(parent, model);
            item.layer = LayerMask.NameToLayer(TableLayer);
            item.transform.localScale = Vector3.one * Scale;
            item.transform.localRotation = Quaternion.Euler(0, angle, 0);
            item.transform.localPosition = position + Vector3.down * mesh.bounds.min.y * Scale;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterials = materials;
            if (isSolid) item.AddComponent<MeshCollider>().sharedMesh = mesh;
            return item;
        }

        private static void AddPlaces(GameObject cabinet, (Vector3 Position, Vector3 Size)[] places)
        {
            foreach (var (position, size) in places)
            {
                AddShelf(cabinet.transform.parent.gameObject, "Shelf", cabinet.transform.TransformPoint(position),
                    cabinet.transform.eulerAngles.y, size * Scale, true);
            }
        }

        private static Shelf AddShelf(GameObject parent, string name, Vector3 position, float angle, Vector3 size, bool isStorage)
        {
            var shelf = LabToolBuilder.AddChild(parent, name).AddComponent<Shelf>();
            shelf.transform.SetPositionAndRotation(position, Quaternion.Euler(0, angle, 0));
            shelf.Setup(size, isStorage);
            return shelf;
        }

        private static void AddBox(GameObject parent, string name, string material, Vector3 position, Vector3 size)
        {
            var box = LabToolBuilder.AddChild(parent, name);
            box.transform.localPosition = position;
            box.AddComponent<MeshFilter>().sharedMesh = CreateBox(size);
            var renderer = box.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LabMaterials.Get(material);
            //Note: the sun shines through the walls
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            box.AddComponent<BoxCollider>().size = size;
        }

        private static Mesh CreateBox(Vector3 size)
        {
            var mesh = new Mesh { name = $"Box {size.x:0.#}x{size.y:0.#}x{size.z:0.#}" };
            var vertices = new Vector3[24];
            var normals = new Vector3[24];
            var coordinates = new Vector2[24];
            var triangles = new int[36];
            var sides = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (var side = 0; side < 6; side++)
            {
                var normal = sides[side];
                var across = Mathf.Abs(normal.y) > 0 ? Vector3.right : Vector3.Cross(Vector3.up, normal);
                var up = Vector3.Cross(normal, across);
                for (var corner = 0; corner < 4; corner++)
                {
                    var point = normal + (corner % 2 == 0 ? -across : across) + (corner < 2 ? -up : up);
                    var index = side * 4 + corner;
                    vertices[index] = Vector3.Scale(point, size) / 2;
                    normals[index] = normal;
                    coordinates[index] = LabModelPainter.Project(vertices[index], normal) / UnitsPerMeter;
                }

                var order = new[] { 0, 1, 2, 2, 1, 3 };
                for (var i = 0; i < 6; i++) triangles[side * 6 + i] = side * 4 + order[i];
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = coordinates;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return LabModelPainter.SaveMesh(mesh);
        }

        private static void AddSign(GameObject parent, string text, Vector3 position, float angle)
        {
            var sign = LabToolBuilder.AddText(parent, "Sign", 14);
            sign.rectTransform.sizeDelta = new Vector2(24, 3);
            sign.text = text;
            sign.fontStyle = FontStyles.Bold;
            sign.color = LabMaterials.Get("LabAccent").color;
            sign.transform.SetPositionAndRotation(position, Quaternion.Euler(0, angle, 0));
        }

        private static void AddJar(GameObject root)
        {
            var visual = LabToolBuilder.AddChild(root, "Visual");
            var parts = LabToolBuilder.AddModel(visual, "bottle_glassware_reagent_bottle_medium", _ => true, _ => LabMaterials.Get("LabGlass"));
            var glass = parts.Find(part => !part.name.Contains("cap"));
            foreach (var cap in parts.Where(part => part != glass)) cap.sharedMaterial = LabMaterials.Get("LabPlastic");

            var content = LabToolBuilder.AddChild(visual, "Liquid").AddComponent<MeshFilter>();
            LabToolBuilder.AddRenderer(content.gameObject, LabToolBuilder.LiquidOrder, LabMaterials.Get("LabLiquid"));
            content.gameObject.SetActive(false);
            var vessel = visual.AddComponent<Vessel>();
            vessel.Setup(LabToolBuilder.Bake(visual, glass), content, LabMaterials.Get("GasTube"));

            var box = visual.GetComponent<BoxCollider>();
            var paper = LabToolBuilder.AddChild(visual, "Label");
            paper.transform.localPosition = new Vector3(0, 0.3f * box.size.y, -box.size.z / 2 - 0.02f);
            paper.AddComponent<MeshFilter>().sharedMesh = CreateBox(new Vector3(1.4f, 0.75f, 0.02f));
            LabToolBuilder.AddRenderer(paper, LabToolBuilder.GlassOrder, LabMaterials.Get("LabPaper"));

            var text = LabToolBuilder.AddText(paper, "Text", 2.4f);
            text.rectTransform.sizeDelta = new Vector2(1.3f, 0.7f);
            text.transform.localPosition = Vector3.back * 0.03f;
            text.color = Color.black;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.8f;
            text.fontSizeMax = 2.4f;

            var jar = visual.AddComponent<SubstanceJar>();
            Set(jar, "vessel", vessel);
            Set(jar, "content", content.GetComponent<Renderer>());
            Set(jar, "powder", LabMaterials.Get("LabPowder"));
            Set(jar, "label", text);
            root.AddComponent<SortingGroup>();
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = LayerMask.NameToLayer(LabToolBuilder.ToolLayer);
        }

        private static void Set(Component component, string field, object value)
        {
            if (value is not Object[] items)
            {
                LabToolBuilder.Set(component, field, value);
                return;
            }

            var serialized = new SerializedObject(component);
            var property = serialized.FindProperty(field);
            property.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
