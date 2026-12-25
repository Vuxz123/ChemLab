using System.IO;
using System.Linq;
using System;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Makes the prefab of the room: walls, benches, cabinets for tools and for substances. The top of the tables is at
    /// height zero, and 15 units are one meter, as for the tools.
    /// </summary>
    public static partial class LabRoomBuilder
    {
        public const string RoomFolder = "Assets/com/ethnicthv/assets/game/room/";
        public const string RoomPath = RoomFolder + "Lab Room.prefab";

        public const string JarPath = RoomFolder + "Substance Jar.prefab";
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

        // How far they open, in degrees and centimeters
        private const float DoorTurn = 100;
        private static readonly Vector3 DrawerMove = new(0, 0, -36);
        private const int JarsPerShelf = 5;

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
            AddStoreroom(room);
            AddChalkboard(room);
            AddClock(room);
            //Note: static things cannot move
            foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>().Where(renderer =>
                         renderer.GetComponentInParent<MovingSurface>() == null && renderer.GetComponentInParent<IControlPanel>() == null &&
                         renderer.GetComponentInParent<Landmark>() == null && renderer.GetComponent<TMP_Text>() == null))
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
            AddFrontWall(parent);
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

            AddMicroscope(parent, new Vector3(x, 0, -17));
            AddScale(parent, new Vector3(x, 0, -10.5f));
            AddAnalyzer(parent, new Vector3(x + 0.8f, 0, -3.2f));
            AddCentrifuge(parent, new Vector3(x + 0.5f, 0, 4.4f));
            AddDesiccator(parent, new Vector3(x + 1, 0, 12));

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
            AddModel(parent, "misc_scale", new Vector3(24, 0, z + 2.5f), 0);
        }

        private static void AddEntrance(GameObject parent)
        {
            AddBox(parent, "Door", "LabDoorWood", new Vector3(Left + 0.3f, _floor + 15.5f, -28.5f), new Vector3(0.6f, 31, 13));
            AddBox(parent, "Door Handle", "LabSteel", new Vector3(Left + 0.9f, _floor + 15, -23.5f), new Vector3(0.8f, 0.4f, 1.6f));
            AddModel(parent, "ppe_lab_gown", new Vector3(Right - 0.6f, 0, -28.5f), 90, false);
            AddBox(parent, "Coat Rail", "LabDoorWood", new Vector3(Right - 0.4f, 19.8f, -28.5f), new Vector3(0.8f, 1, 12));
            AddLandmark(AddModel(parent, "ppe_fire_extinguisher_clamp", new Vector3(-7.5f, -4, Front + 1.4f), 180), "Fire Extinguisher");
        }

        // In the middle of the machines there is something to put a tool on, or to look at
        private static void AddMicroscope(GameObject parent, Vector3 position)
        {
            const float scale = 1.3f * Scale;
            var machine = AddMachine(parent, "machine_microscope", position, scale, _ => true);
            AddLandmark(machine, "Microscope");
            var stage = LabToolBuilder.AddSlot(machine, "Stage", scale * new Vector3(0, 11.5f, -12.4f), ToolSlot.ToolKind.Dish, 3);
            LabToolBuilder.Set(machine.AddComponent<Microscope>(), "stage", stage);
        }

        private static void AddScale(GameObject parent, Vector3 position)
        {
            const float scale = 1.5f * Scale;
            var machine = AddMachine(parent, "machine_electronic_scale", position, scale, _ => true);
            AddLandmark(machine, "Electronic Scale");
            var platform = LabToolBuilder.AddSlot(machine, "Platform", scale * new Vector3(0, 8, 0), ToolSlot.ToolKind.Any, 6);

            var panel = LabToolBuilder.AddChild(machine, "Display");
            panel.transform.localPosition = scale * new Vector3(0, 6.6f, -11.2f);
            panel.transform.localRotation = Quaternion.Euler(35, 0, 0);
            panel.AddComponent<MeshFilter>().sharedMesh = CreateBox(new Vector3(2.4f, 0.7f, 0.1f));
            panel.AddComponent<MeshRenderer>().sharedMaterial = LabMaterials.Get("LabPlastic");
            var text = AddMachineText(panel, new Vector3(0, 0, -0.07f), new Vector2(2.3f, 0.6f), 4.5f);

            var balance = machine.AddComponent<ElectronicScale>();
            LabToolBuilder.Set(balance, "platform", platform);
            LabToolBuilder.Set(balance, "display", text);
        }

        // There is no model of it, so it is made of boxes. The sample stands in the hole of the lower part
        private static void AddAnalyzer(GameObject parent, Vector3 position)
        {
            const float width = 5, depth = 4.6f, low = 1.5f, high = 2.9f, front = 2, hole = 0.62f, holeDepth = 0.5f;
            var machine = LabToolBuilder.AddChild(parent, "Optical Analyzer");
            machine.transform.localPosition = position;
            machine.transform.localRotation = Quaternion.Euler(0, 90, 0);
            var back = depth / 2 - (depth - front) / 2;
            var step = -depth / 2 + front / 2;
            AddPart("Back", "LabMachine", new Vector3(0, high / 2, back), new Vector3(width, high, depth - front));
            AddPart("Foot", "LabPlastic", new Vector3(0, 0.12f, step), new Vector3(width, 0.24f, front));
            AddPart("Front", "LabMachine", new Vector3(0, (low - holeDepth) / 2 + 0.12f, step), new Vector3(width, low - holeDepth - 0.24f, front));

            //Note: around the hole
            const float place = -1.5f;
            var (left, right) = (-width / 2, width / 2);
            var rim = low - holeDepth / 2;
            AddPart("Rim", "LabMachine", new Vector3((left + place - hole / 2) / 2, rim, step), new Vector3(place - hole / 2 - left, holeDepth, front));
            AddPart("Rim", "LabMachine", new Vector3((right + place + hole / 2) / 2, rim, step), new Vector3(right - place - hole / 2, holeDepth, front));
            foreach (var side in new[] { -1, 1 })
                AddPart("Rim", "LabPlastic", new Vector3(place, rim, step + side * (front + hole) / 4), new Vector3(hole, holeDepth, (front - hole) / 2));
            AddPart("Stripe", "LabAccent", new Vector3(0, high + 0.03f, back), new Vector3(width, 0.06f, depth - front));

            machine.AddComponent<SlotGroup>();
            machine.AddComponent<Control>();
            AddLandmark(machine, "Optical Analyzer");
            var holder = LabToolBuilder.AddSlot(machine, "Holder", new Vector3(place, low - holeDepth, step), ToolSlot.ToolKind.Container, hole);
            var panel = AddPart("Display", "LabPlastic", new Vector3(0.75f, (low + high) / 2, back - (depth - front) / 2 - 0.04f), new Vector3(2.8f, 1, 0.08f));
            var text = AddMachineText(panel, new Vector3(0, 0, -0.06f), new Vector2(2.7f, 0.9f), 3.2f);
            text.text = "NO SAMPLE";
            var analyzer = machine.AddComponent<OpticalAnalyzer>();
            LabToolBuilder.Set(analyzer, "holder", holder);
            LabToolBuilder.Set(analyzer, "display", text);

            GameObject AddPart(string name, string material, Vector3 middle, Vector3 size)
            {
                var part = AddBox(machine, name, material, middle, size);
                part.layer = LayerMask.NameToLayer(TableLayer);
                return part;
            }
        }

        private static TextMeshPro AddMachineText(GameObject parent, Vector3 position, Vector2 size, float fontSize)
        {
            var text = LabToolBuilder.AddText(parent, "Text", fontSize);
            text.rectTransform.sizeDelta = size;
            text.transform.localPosition = position;
            text.color = new Color(0.55f, 1, 0.65f);
            text.sortingOrder = 0;
            return text;
        }

        private static void AddCentrifuge(GameObject parent, Vector3 position)
        {
            const string model = "machine_centrifuge";
            const float scale = 1.6f * Scale;
            var machine = AddMachine(parent, model, position, scale, name => !name.EndsWith("lid") && !name.EndsWith("chamber"));
            AddLandmark(machine, "Centrifuge");
            var body = machine.transform.GetChild(0);
            var rotor = AddMovingPart(body, model, name => name.EndsWith("chamber"));
            foreach (var (x, z) in new[] { (-2.7f, -2.2f), (-3.4f, 0.8f), (-1.5f, 3.2f), (1.5f, 3.2f), (3.4f, 0.8f), (2.7f, -2.2f) })
            {
                var place = new Vector3(x, 3.1f, z + 0.2f) - Vector3.up * rotor.transform.localPosition.y;
                LabToolBuilder.AddSlot(rotor, "Hole", place, ToolSlot.ToolKind.Container, 0.5f);
            }

            var lid = AddDoor(body, model, name => name.EndsWith("lid"), new Vector3(80, 0, 0), Vector3.zero);
            var centrifuge = machine.AddComponent<Centrifuge>();
            LabToolBuilder.Set(centrifuge, "lid", lid);
            LabToolBuilder.Set(machine.GetComponent<SlotGroup>(), "cover", lid);
            LabToolBuilder.Set(centrifuge, "rotor", rotor.transform);
        }

        private static void AddDesiccator(GameObject parent, Vector3 position)
        {
            const string model = "machine_desiccator";
            var machine = AddMachine(parent, model, position, Scale, name => !name.EndsWith("lid"));
            AddLandmark(machine, "Desiccator");
            var body = machine.transform.GetChild(0);
            var lid = AddDoor(body, model, name => name.EndsWith("lid"), new Vector3(75, 0, 0), Vector3.zero, new Vector3(0, 24.5f, 21));
            var slot = LabToolBuilder.AddSlot(body.gameObject, "Mesh", new Vector3(0, 3.9f, 0), ToolSlot.ToolKind.Dish, 4);
            var desiccator = machine.AddComponent<Desiccator>();
            LabToolBuilder.Set(desiccator, "lid", lid);
            LabToolBuilder.Set(machine.GetComponent<SlotGroup>(), "cover", lid);
            LabToolBuilder.Set(desiccator, "slot", slot);
            //Note: there is nothing to switch on
            Object.DestroyImmediate(machine.GetComponent<Control>());
        }

        /// <summary>
        /// A machine of the right wall. Its origin is on the table, and all of it is one switch.
        /// </summary>
        private static GameObject AddMachine(GameObject parent, string model, Vector3 position, float scale, Predicate<string> isBody)
        {
            var machine = LabToolBuilder.AddChild(parent, model);
            machine.transform.localPosition = position;
            machine.transform.localRotation = Quaternion.Euler(0, 90, 0);
            var body = LabToolBuilder.AddChild(machine, "Body");
            body.transform.localScale = Vector3.one * scale;
            AddMesh(body, LabModelPainter.Paint(model, model, isBody, Vector3.zero));
            body.transform.localPosition = Vector3.down * scale * body.GetComponent<MeshFilter>().sharedMesh.bounds.min.y;
            machine.AddComponent<SlotGroup>();
            machine.AddComponent<Control>();
            return machine;
        }

        private static void AddMesh(GameObject item, (Mesh Mesh, Material[] Materials) model)
        {
            item.layer = LayerMask.NameToLayer(TableLayer);
            item.AddComponent<MeshFilter>().sharedMesh = model.Mesh;
            item.AddComponent<MeshRenderer>().sharedMaterials = model.Materials;
            item.AddComponent<MeshCollider>().sharedMesh = model.Mesh;
        }

        /// <summary>
        /// Add a part of a model to its body, with its own origin.
        /// </summary>
        private static GameObject AddMovingPart(Transform body, string model, Predicate<string> isWanted, Vector3? pivot = null)
        {
            var (name, origin) = LabModelPainter.FindParts(model, isWanted).First();
            var part = LabToolBuilder.AddChild(body.gameObject, name);
            part.transform.localPosition = pivot ?? origin;
            AddMesh(part, LabModelPainter.Paint(model, name, isWanted, pivot ?? origin));
            return part;
        }

        /// <param name="turn"> How it opens, in degrees </param>
        /// <param name="move"> How it opens, in centimeters </param>
        private static Door AddDoor(Transform body, string model, Predicate<string> isWanted, Vector3 turn, Vector3 move,
            Vector3? pivot = null)
        {
            var door = AddMovingPart(body, model, isWanted, pivot).AddComponent<Door>();
            LabToolBuilder.Set(door, "openTurn", turn);
            LabToolBuilder.Set(door, "openMove", move);
            return door;
        }

        private static GameObject AddCounter(GameObject parent, string model, Vector3 position, float angle)
        {
            position.y = _floor;
            var (mesh, materials) = LabModelPainter.Paint(model, model, name => !IsMoving(name), Vector3.zero);
            var counter = AddModel(parent, model, position, angle, true, (mesh, materials));
            foreach (var (name, pivot) in LabModelPainter.FindParts(model, IsMoving).ToList())
            {
                if (name.Contains("knob")) AddSink(counter, model, name);
                //Note: the doors open to the player, to the left and to the right
                else if (name.Contains("door"))
                    AddDoor(counter.transform, model, part => part == name, new Vector3(0, pivot.x > 0 ? -DoorTurn : DoorTurn, 0), Vector3.zero);
                else AddDoor(counter.transform, model, part => part == name, Vector3.zero, DrawerMove);
            }

            return counter;
        }

        private static bool IsMoving(string part)
        {
            return part.Contains("door") || part.Contains("shelf.") || part.Contains("faucet_knob");
        }

        private static void AddSink(GameObject counter, string model, string knob)
        {
            //Note: measured in the model, in centimeters
            var spout = LabToolBuilder.AddChild(counter, "Spout").transform;
            spout.localPosition = new Vector3(0, 47.7f, -3.9f);
            var drain = LabToolBuilder.AddChild(counter, "Drain").transform;
            drain.localPosition = new Vector3(0, 19.2f, -3.9f);
            var sink = counter.AddComponent<Sink>();
            LabToolBuilder.Set(sink, "spout", spout);
            LabToolBuilder.Set(sink, "drain", drain);
            var handle = AddMovingPart(counter.transform, model, part => part == knob);
            AddLandmark(handle, "Sink");
            LabToolBuilder.Set(sink, "knob", handle.transform);
            LabToolBuilder.Set(sink, "waterMaterial", LabMaterials.Get("GasTube"));
            //Note: not the whole counter
            LabToolBuilder.Set(counter.AddComponent<Control>(), "visiblePart", handle.transform);
        }

        /// <summary>
        /// Let the player search for something that is not a tool.
        /// </summary>
        private static void AddLandmark(GameObject item, string title)
        {
            LabToolBuilder.Set(item.AddComponent<Landmark>(), "title", title);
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
            var cabinet = AddModel(parent, model, middle + Vector3.down * CabinetBack * Scale, angle);
            foreach (var side in new[] { -1, 1 }) AddGlassDoor(cabinet, side);
            return cabinet;
        }

        /// <summary>
        /// The models of the wall cabinets are open, so their doors are made here. In centimeters.
        /// </summary>
        private static void AddGlassDoor(GameObject cabinet, int side)
        {
            const float width = 30.8f, height = 61.5f, thickness = 1.6f, border = 4;
            var door = LabToolBuilder.AddChild(cabinet, "Glass Door");
            door.layer = LayerMask.NameToLayer(TableLayer);
            door.transform.localPosition = new Vector3(side * CabinetBack, 0, -thickness / 2);
            var middle = new Vector3(-side * width / 2, 0, 0);
            var (across, up) = ((width - border) / 2, (height - border) / 2);
            foreach (var edge in new[] { -1, 1 })
            {
                AddPiece("LabFront", middle + Vector3.right * edge * across, new Vector3(border, height, thickness));
                AddPiece("LabFront", middle + Vector3.up * edge * up, new Vector3(width - 2 * border, border, thickness));
            }

            AddPiece("LabGlass", middle, new Vector3(width - 2 * border, height - 2 * border, 0.4f));
            AddPiece("LabSteel", new Vector3(-side * (width - border / 2), -14, -thickness), new Vector3(1.2f, 14, 2));
            var box = door.AddComponent<BoxCollider>();
            box.center = middle;
            box.size = new Vector3(width, height, thickness);
            LabToolBuilder.Set(door.AddComponent<Door>(), "openTurn", new Vector3(0, side > 0 ? -DoorTurn : DoorTurn, 0));

            void AddPiece(string material, Vector3 position, Vector3 size)
            {
                var piece = LabToolBuilder.AddChild(door, material);
                piece.transform.localPosition = position;
                piece.AddComponent<MeshFilter>().sharedMesh = CreateBox(size);
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = LabMaterials.Get(material);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// Put a model with its lowest point at this position.
        /// </summary>
        private static GameObject AddModel(GameObject parent, string model, Vector3 position, float angle, bool isSolid = true,
            (Mesh Mesh, Material[] Materials)? painted = null)
        {
            var (mesh, materials) = painted ?? LabModelPainter.Paint(model);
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

        private static GameObject AddBox(GameObject parent, string name, string material, Vector3 position, Vector3 size)
        {
            var box = LabToolBuilder.AddChild(parent, name);
            box.transform.localPosition = position;
            box.AddComponent<MeshFilter>().sharedMesh = CreateBox(size);
            var renderer = box.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LabMaterials.Get(material);
            //Note: the sun shines through the walls
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            box.AddComponent<BoxCollider>().size = size;
            return box;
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
            sign.rectTransform.sizeDelta = new Vector2(30, 3);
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
            var label = LabToolBuilder.AddSticker(visual, new[] { glass.GetComponent<MeshFilter>() }, 0.36f, new Vector2(1.5f, 0.8f));

            visual.AddComponent<PouringTool>();
            var jar = visual.AddComponent<SubstanceJar>();
            Set(jar, "vessel", vessel);
            Set(jar, "content", content.GetComponent<Renderer>());
            Set(jar, "powder", LabMaterials.Get("LabPowder"));
            Set(jar, "label", label);
            Set(jar, "cap", parts.Find(part => part != glass));
            root.AddComponent<SortingGroup>();
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = LayerMask.NameToLayer(LabToolBuilder.ToolLayer);
        }

        private static void Set(Component component, string field, object value)
        {
            if (value is Object[] items) LabToolBuilder.SetAll(component, field, items);
            else LabToolBuilder.Set(component, field, value);
        }
    }
}
