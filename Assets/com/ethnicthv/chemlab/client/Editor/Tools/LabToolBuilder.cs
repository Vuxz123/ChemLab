using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.plugin;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.client.game.label;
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
        internal const int GlassOrder = 3;
        private const int FlameOrder = 4;
        private const int TextOrder = 5;

        // How many atmospheres more inside than outside break the glass. Estimated: round and narrow glasses hold more, and the
        // filtering flask is thick. The others have no stopper
        private static readonly Dictionary<string, float> Strengths = new()
        {
            { "Erlenmeyer Flask", 1.5f }, { "Small Erlenmeyer Flask", 2 }, { "Florence Flask", 3 }, { "Round Bottom Flask", 3.5f },
            { "Filtering Flask", 4 }, { "Volumetric Flask", 1.5f }, { "Reagent Bottle", 2 }, { "Boiling Tube", 5 }, { "Test Tube", 6 }
        };

        public static readonly (string Name, string Model)[] Containers =
        {
            ("Beaker", "bottle_glassware_beaker_large"),
            ("Erlenmeyer Flask", "bottle_glassware_erlenmeyer_flask_large"),
            ("Small Erlenmeyer Flask", "bottle_glassware_erlenmeyer_flask_small"),
            ("Florence Flask", "bottle_glassware_florence_flask_large"),
            ("Round Bottom Flask", "bottle_glassware_round_bottom_flask_large"),
            ("Filtering Flask", "bottle_glassware_filtering_flask_large"),
            ("Volumetric Flask", "bottle_glassware_volumetric_flask_large"),
            ("Graduated Cylinder", "bottle_glassware_graduated_cylinder_large_base"),
            ("Reagent Bottle", "bottle_glassware_reagent_bottle_large"),
            ("Boiling Tube", "bottle_glassware_boiling_tube_large"),
            ("Test Tube", "bottle_glassware_test_tube_large"),
        };

        /// <summary> It is made smaller, so that it fits into the centrifuge </summary>
        public const string CentrifugeTube = "Centrifuge Tube";

        /// <summary> For a sample, it fits into the analyzer </summary>
        public const string SampleTube = "Sample Tube";

        /// <summary> The marks of a glass, in milliliters. The middle and the long ones are multiples </summary>
        public class GlassScale
        {
            public float First, Last, Step, Middle, Long;
        }

        private struct MarkLine
        {
            public float Height;

            /// <summary> 0 is the shortest </summary>
            public int Rank;

            /// <summary> Null for most </summary>
            public string Text;
        }

        /// <summary> The others have none, as the real ones </summary>
        public static readonly IReadOnlyDictionary<string, GlassScale> Scales = new Dictionary<string, GlassScale>
        {
            ["Beaker"] = new() { First = 200, Last = 2000, Step = 100, Middle = 500, Long = 500 },
            ["Erlenmeyer Flask"] = new() { First = 200, Last = 1000, Step = 50, Middle = 100, Long = 200 },
            ["Small Erlenmeyer Flask"] = new() { First = 30, Last = 150, Step = 10, Middle = 50, Long = 50 },
            ["Filtering Flask"] = new() { First = 200, Last = 1000, Step = 50, Middle = 100, Long = 200 },
            ["Volumetric Flask"] = new() { First = 1500, Last = 1500, Step = 1, Middle = 1500, Long = 1500 },
            ["Graduated Cylinder"] = new() { First = 10, Last = 500, Step = 5, Middle = 25, Long = 50 },
            [CentrifugeTube] = new() { First = 1, Last = 15, Step = 1, Middle = 5, Long = 5 }
        };

        // The model is larger than what light goes through
        private const float SampleTubeScale = 0.6f;

        // On a thinner glass there is no room for numbers, they are beside it
        private const float ThinRadius = 0.2f;

        // Around the glass, 180 is the side of the player. The name is beside the marks
        private const float MarksAngle = 130;
        private const float NameAngle = 215;

        private const string LabelPath = "Assets/com/ethnicthv/assets/game/label/Label.prefab";

        // Of the label with the name, as parts of the height of a tool. The first with enough room is taken
        private static readonly float[] LabelHeights = { 0.4f, 0.3f, 0.5f, 0.6f, 0.7f };

        // Handles are thin, this is still easy to look at
        private const float SmallestSide = 0.7f;

        // Of glass, for a container of one liter
        private const float GramsPerLiter = 250;

        [MenuItem("Tools/Chemlab/Build Lab Tools")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ToolFolder);
            LabMaterials.BuildAll();
            LabEffectBuilder.BuildAll();
            foreach (var name in Tools.Keys) Build(name);
            AssetDatabase.SaveAssets();
        }

        /// <summary> Make only this tool again </summary>
        public static void Build(string name)
        {
            Save(name, Tools[name]);
        }

        private static readonly Dictionary<string, Action<GameObject>> Tools = CreateTools();

        private static Dictionary<string, Action<GameObject>> CreateTools()
        {
            var tools = Containers.ToDictionary(container => container.Name,
                container => (Action<GameObject>)(visual => AddContainer(visual, container.Name, container.Model, Scale)));
            tools[CentrifugeTube] = visual => AddContainer(visual, CentrifugeTube, "bottle_glassware_centrifuge_tube", 0.66f * Scale);
            tools[SampleTube] = visual => AddContainer(visual, SampleTube, "bottle_glassware_vial_small", SampleTubeScale * Scale);
            tools["Tablet"] = AddTablet;
            tools["Spoon"] = AddSpoon;
            tools["Thermometer"] = AddThermometer;
            tools["pH Meter"] = AddPhMeter;
            tools["Litmus Paper"] = AddLitmusPaper;
            tools["Pipet"] = visual => AddPipet(visual, "bottle_pipet", 0.01f, false, 1, 2, 5, 10);
            tools["Dropper"] = visual => AddPipet(visual, "bottle_dropper", 0.002f, true);
            tools["Titration Stand"] = AddTitrationStand;
            tools["Separation Stand"] = AddSeparationStand;
            tools["Filter Stand"] = AddFilterStand;
            tools["Condenser Stand"] = AddCondenserStand;
            tools["Crucible"] = AddCrucible;
            tools["Crucible Tongs"] = AddTongs;
            tools["Flame Test Wire"] = AddFlameWire;
            tools["Chalk"] = AddChalk;
            tools["Label Roll"] = AddLabelRoll;
            tools["Test Tube Rack"] = AddTubeRack;
            tools["Iron Stand"] = AddIronStand;
            tools["Hot Plate"] = AddHotPlate;
            tools["Bunsen Burner"] = AddBurner;
            tools["Evaporating Dish"] = visual => AddDish(visual, AddPaintedModel(visual, "dish_evaporating_dish"));
            tools["Watch Glass"] = visual => AddDish(visual,
                AddModel(visual, "dish_watch_glass", _ => true, _ => LabMaterials.Get("LabGlass"))[0]);
            return tools;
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

        private static void AddContainer(GameObject visual, string name, string modelName, float scale)
        {
            //Note: the caps of the bottles are left out, because gas leaves through the mouth
            var model = AddModel(visual, modelName, part => !part.name.Contains("_cap"), GetGlassMaterial, scale);
            var glass = model.Find(part => part.sharedMaterial.name == "LabGlass");
            var shape = Bake(visual, glass);

            var vessel = AddLiquid(visual, shape);

            var fire = AddEffect(visual, "BurnGas", FlameOrder);
            PlaceFlame(fire, shape.Top, 8 * shape.GetSmallestRadius(shape.Top));

            var bottle = visual.AddComponent<BottleBehaviour>();
            Set(bottle, "heatConductivity", 1f);
            Set(bottle, "maxVolume", GetCapacity(shape));
            Set(bottle, "emptyMass", Mathf.Round(GramsPerLiter * Mathf.Pow(GetCapacity(shape), 2 / 3f)));
            Set(bottle, "strength", Strengths.GetValueOrDefault(name));
            visual.AddComponent<PouringTool>();
            Set(bottle, "vessel", vessel);

            var burner = visual.AddComponent<ChemicalTubeBurnerPlugin>();
            Set(burner, "bottleBehaviour", bottle);
            Set(burner, "fireEffect", fire);
            if (!Scales.TryGetValue(name, out var scaleMarks))
            {
                AddName(visual, glass);
                return;
            }

            AddMarks(visual, glass, shape, name, GetCapacity(shape), scaleMarks);
            Set(vessel, "marks", visual.transform.Find("Marks"));
            AddName(visual, glass, NameAngle);
        }

        private static Vessel AddLiquid(GameObject visual, VesselShape shape)
        {
            var liquid = AddChild(visual, "Liquid").AddComponent<MeshFilter>();
            AddRenderer(liquid.gameObject, LiquidOrder, LabMaterials.Get("LabLiquid"));
            liquid.gameObject.SetActive(false);
            var vessel = visual.AddComponent<Vessel>();
            vessel.Setup(shape, liquid, LabMaterials.Get("GasTube"));
            return vessel;
        }

        private static void AddHotPlate(GameObject visual)
        {
            const string model = "machine_hot_plate";
            var body = AddPaintedModel(visual, model, IsBody);
            var parts = LabModelPainter.FindParts(model, name => !IsBody(name)).OrderBy(part => part.Pivot.x)
                .Select(part => AddControl(visual, body.transform, model, part)).ToArray();
            var (lever, cooler, warmer) = (parts[0], parts[1], parts[2]);
            Set(warmer, "number", 1);
            Set(cooler, "number", 2);

            var bounds = visual.GetComponent<BoxCollider>();
            var plate = AddSlot(visual, "Plate", new Vector3(0, FindTop(visual, body), 0), ToolSlot.ToolKind.Heatable, bounds.size.z);
            visual.AddComponent<SlotGroup>();

            var text = AddScreen(visual, body, new Vector2(-6.4f, 5.2f) * Scale, new Vector2(10.6f, 3.6f) * Scale);

            var heater = visual.AddComponent<HeaterBehaviour>();
            Set(heater, "heatModeText", text);
            Set(heater, "onOffIndicator", body);
            Set(heater, "onOffMaterial", Array.IndexOf(body.sharedMaterials, LabMaterials.Get("LabLight")));
            Set(heater, "plate", plate);
            Set(heater, "lever", lever.transform);
            SetAll(heater, "knobs", new[] { cooler.transform, warmer.transform });

            bool IsBody(string name) => name == model;
        }

        /// <summary>
        /// A dark display that lies on the front of a machine.
        /// </summary>
        /// <param name="visual"> The machine </param>
        /// <param name="body"> What the display is on </param>
        /// <param name="place"> The middle, seen from the front of the model </param>
        /// <param name="size"> Of the display </param>
        private static TextMeshPro AddScreen(GameObject visual, MeshRenderer body, Vector2 place, Vector2 size)
        {
            const float thickness = 0.04f;
            var surface = LabelSurface.Of(visual.transform, new[] { body.GetComponent<MeshFilter>() });
            var start = (Vector3)(place + (Vector2)body.transform.localPosition) + 10 * Vector3.back;
            if (!surface.TryHit(new Ray(start, Vector3.forward), 20, out var point, out var normal))
                throw new ArgumentException("There is no front at this place", nameof(place));

            var turn = Quaternion.LookRotation(-normal);
            var screen = AddTip(visual, "Screen", point, new Vector3(size.x, size.y, 2 * thickness), "Cube.fbx", "LabRubber");
            screen.transform.localRotation = turn;
            var text = AddText(visual, "Temperature", 4);
            text.rectTransform.sizeDelta = size;
            text.color = new Color(0.45f, 1, 0.55f);
            text.transform.localPosition = point + (thickness + 0.01f) * normal;
            text.transform.localRotation = turn;
            return text;
        }

        private static Control AddControl(GameObject visual, Transform body, string model, (string Name, Vector3 Pivot) part)
        {
            const float size = 0.9f;
            var (mesh, materials) = LabModelPainter.Paint(model, part.Name, name => name == part.Name, part.Pivot);
            var control = AddChild(visual, part.Name);
            control.transform.localPosition = body.localPosition + Scale * part.Pivot;
            control.transform.localScale = Vector3.one * Scale;
            control.AddComponent<MeshFilter>().sharedMesh = mesh;
            AddRenderer(control, GlassOrder, materials);
            var collider = control.AddComponent<BoxCollider>();
            collider.size = Vector3.Max(collider.size, new Vector3(size, size, 0.3f) / Scale);
            return control.AddComponent<Control>();
        }

        private static void AddBurner(GameObject visual)
        {
            AddPaintedModel(visual, "heating_equipment_bunsen_burner_003");
            var flame = AddEffect(visual, "BurnGas", FlameOrder);
            PlaceFlame(flame, visual.GetComponent<BoxCollider>().size.y, 3);
            flame.SetVector4("Color", Vector4.one);
            Set(visual.AddComponent<IgnitorBehaviour>(), "flame", flame);
            visual.AddComponent<Control>();
        }

        // It lies on the table with the tip away from the player
        private static void AddSpoon(GameObject visual)
        {
            AddPaintedModel(visual, "misc_scoopula", null, Quaternion.Euler(-90, 0, 0));
            var bounds = GetSolidBounds(visual);
            var heap = AddChild(visual, "Solid");
            heap.AddComponent<MeshFilter>().sharedMesh = GetHeap();
            AddRenderer(heap, GlassOrder + 1, LabMaterials.Get("LabPowder"));
            heap.transform.localPosition = new Vector3(0, 0.5f * bounds.size.y, 0.36f * bounds.size.z);
            heap.transform.localScale = new Vector3(0.24f, 0.3f, 0.4f);
            Set(visual.AddComponent<Spoon>(), "heap", heap.GetComponent<Renderer>());
            Widen(visual);
        }

        // It lies on the table with its screen up. There is no model of it
        private static void AddTablet(GameObject visual)
        {
            const float width = 3.3f, length = 2.3f, thickness = 0.12f, border = 0.16f;
            AddTip(visual, "Case", thickness / 2 * Vector3.up, new Vector3(width, thickness, length), "Cube.fbx", "LabPlastic");
            AddTip(visual, "Screen", thickness * Vector3.up, new Vector3(width - 2 * border, 0.01f, length - 2 * border), "Cube.fbx", "LabFront");
            var apps = new[] { ("Moles", "LabAccent"), ("Solution", "LabRed"), ("Dilution", "LabBrass") };
            for (var i = 0; i < apps.Length; i++)
            {
                var place = new Vector3((i - 1) * 0.92f, thickness + 0.01f, 0.12f);
                AddTip(visual, apps[i].Item1, place, new Vector3(0.6f, 0.01f, 0.6f), "Cube.fbx", apps[i].Item2);
                AddFlatText(apps[i].Item1, place + new Vector3(0, 0.01f, -0.47f), 1.3f, new Color(0.1f, 0.12f, 0.16f));
                AddFlatText(apps[i].Item1[..1], place + new Vector3(0, 0.01f, 0), 4, Color.white);
            }

            var box = visual.AddComponent<BoxCollider>();
            box.size = new Vector3(width, thickness, length);
            box.center = thickness / 2 * Vector3.up;
            Set(visual.AddComponent<Tablet>(), "mass", 480f);
            visual.AddComponent<Control>();
            Widen(visual);

            void AddFlatText(string content, Vector3 place, float size, Color color)
            {
                var text = AddText(visual, "Text", size);
                text.rectTransform.sizeDelta = new Vector2(0.92f, 0.5f);
                text.transform.localPosition = place;
                text.transform.localRotation = Quaternion.Euler(90, 0, 0);
                text.color = color;
                text.text = content;
            }
        }

        private static void AddThermometer(GameObject visual)
        {
            AddProbe<Thermometer>(visual);
        }

        private static void AddPhMeter(GameObject visual)
        {
            var body = AddProbe<PhMeter>(visual);
            body.sharedMaterials = body.sharedMaterials
                .Select(material => material.name == "LabRed" ? LabMaterials.Get("LabAccent") : material).ToArray();
        }

        private static MeshRenderer AddProbe<T>(GameObject visual) where T : Probe
        {
            //Note: with the display up
            var body = AddPaintedModel(visual, "heating_equipment_electronic_thermometer", null,
                Quaternion.AngleAxis(-90, Vector3.right) * Quaternion.AngleAxis(180, Vector3.up));
            var bounds = GetSolidBounds(visual);
            var text = AddText(visual, "Display", 1.3f);
            text.rectTransform.sizeDelta = new Vector2(1.2f, 0.4f);
            text.color = Color.black;
            text.transform.localPosition = new Vector3(0, bounds.size.y + 0.02f, -0.26f * bounds.size.z);
            text.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Set(visual.AddComponent<T>(), "display", text);
            Widen(visual);
            return body;
        }

        // A strip, with the end that is dipped away from the player
        private static void AddLitmusPaper(GameObject visual)
        {
            const float width = 0.35f, length = 1.8f, thickness = 0.03f, dipped = 0.6f;
            AddStrip("Paper", -dipped / 2, length - dipped, "LabPaper");
            var tip = AddStrip("Tip", (length - dipped) / 2, dipped, "LabPowder");
            var box = visual.AddComponent<BoxCollider>();
            box.size = new Vector3(width, thickness, length);
            box.center = Vector3.up * thickness / 2;
            var paper = visual.AddComponent<LitmusPaper>();
            Set(paper, "tip", tip);
            Set(paper, "mass", 1f);
            Widen(visual);

            MeshRenderer AddStrip(string name, float place, float size, string material)
            {
                var strip = AddChild(visual, name);
                strip.transform.localPosition = new Vector3(0, thickness / 2, place);
                strip.transform.localScale = new Vector3(width, thickness, size);
                strip.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                return AddRenderer(strip, GlassOrder, LabMaterials.Get(material));
            }
        }

        // It lies on the table with the tip away from the player
        private static void AddPipet(GameObject visual, string modelName, float capacity, bool isDropwise, params float[] volumes)
        {
            var tube = AddChild(visual, "Tube");
            var parts = AddModel(tube, modelName, _ => true,
                material => LabMaterials.Get(material.name.Contains("25%") ? "LabGlass" : "LabRubber"));
            var size = tube.GetComponent<BoxCollider>().size;
            UnityEngine.Object.DestroyImmediate(tube.GetComponent<BoxCollider>());
            var glass = parts[0];
            var (vertices, triangles) = ReadGlass(tube, glass);
            var shape = VesselBaker.Bake(vertices, triangles, vertices.Min(vertex => vertex.y) + 0.02f);
            var vessel = AddLiquid(tube, shape);
            tube.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            tube.transform.localPosition = new Vector3(0, size.z / 2, size.y / 2);

            var box = visual.AddComponent<BoxCollider>();
            box.size = new Vector3(size.x, size.z, size.y);
            box.center = Vector3.up * size.z / 2;
            var pipet = visual.AddComponent<Pipet>();
            Set(pipet, "capacity", capacity);
            Set(pipet, "isDropwise", isDropwise);
            Set(pipet, "vessel", vessel);
            Set(pipet, "mass", 20f);
            SetNumbers(pipet, "volumes", volumes);
            Widen(visual);
        }

        // The bulb of rubber is a part of the same mesh
        private static (Vector3[] Vertices, int[] Triangles) ReadGlass(GameObject visual, MeshRenderer part)
        {
            var (vertices, _) = ReadMesh(visual, part);
            var materials = part.sharedMaterials;
            var glass = Array.FindIndex(materials, material => material.name == "LabGlass");
            var triangles = part.GetComponent<MeshFilter>().sharedMesh.GetTriangles(glass);
            var used = triangles.Distinct().ToList();
            var places = used.Select((vertex, place) => (vertex, place)).ToDictionary(pair => pair.vertex, pair => pair.place);
            return (used.Select(vertex => vertices[vertex]).ToArray(), triangles.Select(vertex => places[vertex]).ToArray());
        }

        // The tube is above the origin, so that it can be filled as any other container
        private static void AddTitrationStand(GameObject visual)
        {
            const string model = "funnel_buret";
            //Note: measured in the models, in centimeters
            const float plateTop = 3.3f, tipHeight = 22, tipDepth = 26.26f, tapDepth = 8.25f, rodPlace = 12.6f, rodHeight = 61.5f;
            //Note: the model holds more than a liter, so the tube is made thin and the tap is made small
            const float length = 0.5f, tapSize = 0.3f, milliliters = 50;
            var stand = AddPart(visual, "heating_equipment_iron_stand", new Vector3(-0.7f, 5.1f, rodPlace - 1.95f), Quaternion.identity);
            var origin = tipHeight + length * tipDepth;
            AddPart(visual, "clamp_titration_clamp_004", new Vector3(1.6f, origin + 9, rodPlace), Quaternion.Euler(0, -90, 0));

            var glass = AddPart(visual, "Buret Tube", new Vector3(0, origin, 0), Quaternion.identity, model, name => name == model);
            var bottom = Scale * (origin - length * tapDepth);
            var narrow = Bake(length);
            var width = length * Mathf.Sqrt(milliliters / 1000 / GetExactCapacity(narrow));
            var shape = Bake(width);

            var tap = Scale * (origin - length * tapDepth) * Vector3.up;
            var nozzle = AddPart(visual, "Buret Tap", Vector3.zero, Quaternion.identity, model, name => name.EndsWith("nozzle"));
            PlaceTap(nozzle, Vector3.zero);
            var pivot = new Vector3(-11.08f, -tapDepth, 0);
            var knob = AddPart(visual, "Buret Knob", Vector3.zero, Quaternion.identity, model, name => name.EndsWith("knob"), pivot);
            PlaceTap(knob, pivot);
            AddBuretMarks(visual, glass, shape, (int)milliliters);

            var bounds = stand.bounds;
            var box = visual.AddComponent<BoxCollider>();
            box.size = new Vector3(bounds.size.x, Scale * plateTop, bounds.size.z);
            box.center = new Vector3(bounds.center.x, Scale * plateTop / 2, bounds.center.z);
            AddBox("Rod", new Vector3(-0.7f, rodHeight / 2, rodPlace), new Vector3(3, rodHeight, 3));
            AddBox("Tube", new Vector3(0, origin + length * 20, 0), new Vector3(4, length * 76, 4));

            var vessel = AddLiquid(visual, shape);
            Set(vessel, "marks", visual.transform.Find("Marks"));
            var bottle = visual.AddComponent<BottleBehaviour>();
            Set(bottle, "heatConductivity", 1f);
            Set(bottle, "maxVolume", milliliters / 1000);
            Set(bottle, "emptyMass", 2000f);
            Set(bottle, "vessel", vessel);

            visual.AddComponent<SlotGroup>();
            var plate = AddSlot(visual, "Plate", Vector3.up * Scale * plateTop, ToolSlot.ToolKind.Container, 3);
            plate.Setup(ToolSlot.ToolKind.Container, 3, Scale * (tipHeight - plateTop));
            var tip = AddChild(visual, "Tip").transform;
            tip.localPosition = Vector3.up * Scale * tipHeight;
            var buret = visual.AddComponent<Buret>();
            Set(buret, "vessel", vessel);
            Set(buret, "plate", plate);
            Set(buret, "tip", tip);
            Set(buret, "knob", knob.transform);

            VesselShape Bake(float thickness)
            {
                glass.transform.localScale = Scale * new Vector3(thickness, length, thickness);
                var (vertices, triangles) = ReadMesh(visual, glass);
                return VesselBaker.Bake(vertices, triangles, bottom);
            }

            void PlaceTap(MeshRenderer part, Vector3 place)
            {
                part.transform.localScale = Vector3.one * Scale * tapSize;
                part.transform.localPosition = tap + Scale * tapSize * (place + Vector3.up * tapDepth);
            }

            void AddBox(string name, Vector3 center, Vector3 size)
            {
                var part = AddChild(visual, name).AddComponent<BoxCollider>();
                part.center = Scale * center;
                part.size = Scale * size;
            }
        }

        // Measured in the models, in centimeters. The middle of the plate is the origin.
        private const float StandPlateTop = 3.3f;
        private const float StandRodPlace = 12.6f;
        private const float StandRodHeight = 61.5f;
        private const float StandTipHeight = 22;

        /// <summary> A stand with a place for a flask, and a tip above it that a liquid leaves from </summary>
        private static (ToolSlot Plate, Transform Tip) AddStand(GameObject visual)
        {
            var stand = AddPart(visual, "heating_equipment_iron_stand", new Vector3(0, 5.1f, StandRodPlace - 1.95f), Quaternion.identity);
            var bounds = stand.bounds;
            var box = visual.AddComponent<BoxCollider>();
            box.size = new Vector3(bounds.size.x, Scale * StandPlateTop, bounds.size.z);
            box.center = new Vector3(bounds.center.x, Scale * StandPlateTop / 2, bounds.center.z);
            AddStandBox(visual, "Rod", new Vector3(0, StandRodHeight / 2, StandRodPlace), new Vector3(3, StandRodHeight, 3));

            visual.AddComponent<SlotGroup>();
            var plate = AddSlot(visual, "Plate", Vector3.up * Scale * StandPlateTop, ToolSlot.ToolKind.Container, 3);
            plate.Setup(ToolSlot.ToolKind.Container, 3, Scale * (StandTipHeight - StandPlateTop));
            var tip = AddChild(visual, "Tip").transform;
            tip.localPosition = Vector3.up * Scale * StandTipHeight;
            return (plate, tip);
        }

        private static void AddStandBox(GameObject visual, string name, Vector3 center, Vector3 size)
        {
            var part = AddChild(visual, name).AddComponent<BoxCollider>();
            part.center = Scale * center;
            part.size = Scale * size;
        }

        private static void AddStandRing(GameObject visual, float height)
        {
            AddPart(visual, "clamp_ring_clamp", new Vector3(-0.75f, height, StandRodPlace - 3.6f),
                Quaternion.Euler(0, 180, 0) * Quaternion.Euler(0, 0, 90));
        }

        private static Vessel AddStandVessel(GameObject visual, VesselShape shape, float liters)
        {
            var vessel = AddLiquid(visual, shape);
            var bottle = visual.AddComponent<BottleBehaviour>();
            Set(bottle, "heatConductivity", 1f);
            Set(bottle, "maxVolume", liters);
            Set(bottle, "emptyMass", 2000f);
            Set(bottle, "vessel", vessel);
            return vessel;
        }

        private static void SetStandVessel(StandVessel component, Vessel vessel, ToolSlot plate, Transform tip)
        {
            Set(component, "vessel", vessel);
            Set(component, "plate", plate);
            Set(component, "tip", tip);
        }

        private static void AddSeparationStand(GameObject visual)
        {
            const string model = "funnel_seperatory_funnel";
            const float length = 0.38f, tipDepth = 25.88f, tapDepth = 8.25f, liters = 0.25f;
            var (plate, tip) = AddStand(visual);
            var origin = StandTipHeight + length * tipDepth;
            var bottom = Scale * (origin - length * tapDepth);

            var glass = AddPart(visual, "Separatory Funnel", new Vector3(0, origin, 0), Quaternion.identity, model, name => name == model);
            var width = length * Mathf.Sqrt(liters / GetExactCapacity(Bake(length)));
            var shape = Bake(width);
            AddPart(visual, "Separatory Funnel Tap", new Vector3(0, origin, 0), Quaternion.identity, model, name => name.EndsWith("nozzle"))
                .transform.localScale = Vector3.one * Scale * length;
            var pivot = new Vector3(-11.08f, -tapDepth, 0);
            var knob = AddPart(visual, "Separatory Funnel Knob", new Vector3(0, origin, 0) + length * pivot, Quaternion.identity, model,
                name => name.EndsWith("knob"), pivot);
            knob.transform.localScale = Vector3.one * Scale * length;

            var top = shape.Top / Scale;
            AddStandRing(visual, Mathf.Lerp(origin, top, 0.35f));
            AddStandBox(visual, "Glass", new Vector3(0, (origin + top) / 2, 0), new Vector3(8, top - origin, 8));
            var vessel = AddStandVessel(visual, shape, liters);
            var funnel = visual.AddComponent<SeparatoryFunnel>();
            SetStandVessel(funnel, vessel, plate, tip);
            Set(funnel, "knob", knob.transform);
            Set(visual.GetComponent<BottleBehaviour>(), "emptiesFromBelow", true);

            VesselShape Bake(float thickness)
            {
                glass.transform.localScale = Scale * new Vector3(thickness, length, thickness);
                var (vertices, triangles) = ReadMesh(visual, glass);
                return VesselBaker.Bake(vertices, triangles, bottom);
            }
        }

        private static void AddFilterStand(GameObject visual)
        {
            const string model = "funnel_b_chner_funnel";
            const float size = 0.5f, stem = 18.52f;
            var (plate, tip) = AddStand(visual);
            var glass = AddPart(visual, "Filter Funnel", new Vector3(0, StandTipHeight + size * stem, 0), Quaternion.identity, model);
            glass.transform.localScale = Vector3.one * Scale * size;
            var (vertices, triangles) = ReadMesh(visual, glass);

            //Note: the paper lies where the cone begins
            var widest = vertices.Max(GetWidth);
            var floor = vertices.Where(vertex => GetWidth(vertex) > 0.95f * widest).Min(vertex => vertex.y);
            var shape = VesselBaker.Bake(vertices, triangles, floor + 0.02f);
            var radius = shape.GetSmallestRadius(shape.Bottom);
            AddTip(visual, "Paper", Vector3.up * floor, new Vector3(radius, 0.01f, radius), "Cylinder.fbx", "LabPaper");

            var (low, top) = (floor / Scale, shape.Top / Scale);
            AddStandRing(visual, low);
            AddStandBox(visual, "Glass", new Vector3(0, (low + top) / 2, 0), new Vector3(10, top - low, 10));
            var vessel = AddStandVessel(visual, shape, GetCapacity(shape));
            SetStandVessel(visual.AddComponent<FilterFunnel>(), vessel, plate, tip);

            float GetWidth(Vector3 vertex) => new Vector2(vertex.x, vertex.z).magnitude;
        }

        // There is no model of it, so it is made of tubes
        private static void AddCondenserStand(GameObject visual)
        {
            var (plate, tip) = AddStand(visual);
            Vector3 start = new(-17, 47, 0), end = new(0, 28, 0), direction = (end - start).normalized;
            Vector3 mouth = start + Vector3.up * 5, low = Vector3.up * StandTipHeight;
            AddTube("Inner Tube", start, end, 0.6f, "LabGlass");
            AddTube("Inlet", mouth, start, 0.9f, "LabGlass");
            AddTube("Outlet", end, low, 0.6f, "LabGlass");
            var (from, to) = (start + 2.5f * direction, end - 2.5f * direction);
            AddTube("Cooling Tube", from, to, 1.9f, "LabGlass");
            foreach (var place in new[] { from, to }) AddTube("Seal", place - 0.4f * direction, place + 0.4f * direction, 2.1f, "LabRubber");
            var side = new Vector3(-direction.y, direction.x, 0);
            side *= Mathf.Sign(side.y);
            AddTube("Water Outlet", from + 2 * direction, from + 2 * direction + 4 * side, 0.5f, "LabAccent");
            AddTube("Water Inlet", to - 2 * direction, to - 2 * direction - 4 * side, 0.5f, "LabAccent");

            var held = Vector3.Lerp(from, to, 0.75f);
            AddTube("Holder", held + Vector3.forward * 1.8f, new Vector3(held.x, held.y, StandRodPlace), 0.4f, "LabSteel");
            AddTube("Clamp", new Vector3(held.x, held.y, StandRodPlace), new Vector3(1.2f, held.y, StandRodPlace), 0.7f, "LabSteel");
            AddStandBox(visual, "Tube", (start + end) / 2 + Vector3.up * 2, new Vector3(17, 24, 4));

            var condenser = visual.AddComponent<Condenser>();
            Set(condenser, "plate", plate);
            Set(condenser, "tip", tip);
            Set(condenser, "inlet", AddPlace("Mouth", mouth));
            Set(condenser, "inletEnd", AddPlace("Mouth End", start));
            Set(condenser, "dropMaterial", LabMaterials.Get("GasTube"));
            Set(visual.AddComponent<ToolRack>(), "mass", 2200f);

            void AddTube(string name, Vector3 bottom, Vector3 top, float radius, string material)
            {
                var tube = AddTip(visual, name, Scale * (bottom + top) / 2,
                    Scale * new Vector3(radius, Vector3.Distance(bottom, top) / 2, radius), "Cylinder.fbx", material);
                tube.transform.localRotation = Quaternion.FromToRotation(Vector3.up, top - bottom);
            }

            Transform AddPlace(string name, Vector3 place)
            {
                var child = AddChild(visual, name).transform;
                child.localPosition = Scale * place;
                return child;
            }
        }

        /// <summary>
        /// A line for each milliliter that has left, on the side of the player, and a number for each ten.
        /// </summary>
        private static void AddBuretMarks(GameObject visual, MeshRenderer glass, VesselShape shape, int milliliters)
        {
            var lines = Enumerable.Range(0, milliliters + 1).Select(mark => new MarkLine
            {
                Height = Vessel.FindLevel(shape, 1 - (float)mark / milliliters),
                Rank = mark % 10 == 0 ? 2 : mark % 5 == 0 ? 1 : 0, Text = mark % 10 == 0 ? mark.ToString() : null
            });
            AddMarks(visual, glass, "Buret Marks", lines, 180, new[] { 60f, 120f, 170f });
        }

        /// <summary>
        /// Lines on the front of a container, where that much liquid ends.
        /// </summary>
        private static void AddMarks(GameObject visual, MeshRenderer glass, VesselShape shape, string name, float liters, GlassScale scale)
        {
            var count = Mathf.RoundToInt((scale.Last - scale.First) / scale.Step);
            var lines = Enumerable.Range(0, count + 1).Select(i => scale.First + i * scale.Step).Select(mark => new MarkLine
            {
                Height = Vessel.FindLevel(shape, mark / CubicCentimetersPerLiter / liters),
                Rank = mark % scale.Long == 0 ? 2 : mark % scale.Middle == 0 ? 1 : 0,
                Text = mark % scale.Long == 0 ? mark.ToString("0") : null
            });
            AddMarks(visual, glass, name + " Marks", lines, MarksAngle, new[] { 26f, 42f, 60f });
        }

        /// <param name="glass"> The lines lie on it </param>
        /// <param name="angle"> Where their middle is, 180 is the side of the player </param>
        /// <param name="turns"> How far each rank goes around, in degrees </param>
        private static void AddMarks(GameObject visual, MeshRenderer glass, string name, IEnumerable<MarkLine> lines, float angle, float[] turns)
        {
            const int steps = 10;
            const float gap = 0.006f, far = 10;
            var thicknesses = new[] { 0.009f, 0.013f, 0.018f };
            var surface = LabelSurface.Of(visual.transform, new[] { glass.GetComponent<MeshFilter>() });
            var marks = AddChild(visual, "Marks");
            marks.transform.localRotation = Quaternion.Euler(0, angle, 0);
            var (vertices, normals, triangles) = (new List<Vector3>(), new List<Vector3>(), new List<int>());
            foreach (var line in lines)
            {
                var turn = turns[line.Rank];
                for (var i = 0; i <= steps; i++)
                {
                    var (place, direction) = FindPlace(line.Height, turn * ((float)i / steps - 0.5f));
                    foreach (var side in new[] { -1, 1 })
                    {
                        vertices.Add(marks.transform.InverseTransformPoint(place + side * thicknesses[line.Rank] / 2 * Vector3.up));
                        normals.Add(marks.transform.InverseTransformDirection(direction));
                    }

                    if (i == 0) continue;
                    var last = vertices.Count - 1;
                    //Note: from both sides, as the glass can be looked through
                    triangles.AddRange(new[] { last - 3, last - 2, last - 1, last - 1, last - 2, last });
                    triangles.AddRange(new[] { last - 3, last - 1, last - 2, last - 1, last, last - 2 });
                }

                if (line.Text == null) continue;
                //Note: to the right of the line, for the one who looks at it
                const float height = 0.17f, letter = 0.085f;
                var width = letter * line.Text.Length;
                var end = FindPlace(line.Height, -turn / 2);
                var radius = new Vector2(end.Place.x, end.Place.z).magnitude;
                var (point, normal) = radius < ThinRadius
                    ? (marks.transform.TransformPoint(new Vector3(-radius - width / 2 - 0.05f, line.Height, 0)), marks.transform.forward)
                    : FindPlace(line.Height, -turn / 2 - Mathf.Rad2Deg * (width / 2 + 0.05f) / radius);
                var number = AddText(visual, $"Mark {line.Text}", 1.5f);
                number.rectTransform.sizeDelta = new Vector2(width + 0.1f, height);
                number.textWrappingMode = TextWrappingModes.NoWrap;
                number.transform.localPosition = point + 0.015f * normal;
                number.transform.localRotation = Quaternion.LookRotation(-normal);
                number.color = Color.black;
                number.text = line.Text;
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            marks.AddComponent<MeshFilter>().sharedMesh = LabModelPainter.SaveMesh(mesh);
            AddRenderer(marks, GlassOrder + 1, LabMaterials.Get("LabRubber"));

            (Vector3 Place, Vector3 Direction) FindPlace(float height, float turn)
            {
                var direction = Quaternion.Euler(0, angle + turn, 0) * Vector3.forward;
                if (!surface.TryHit(new Ray(height * Vector3.up + far * direction, -direction), far, out var place, out _))
                    throw new ArgumentException($"There is no glass at {height}", nameof(lines));
                return (place + gap * direction, direction);
            }
        }

        private static void SetNumbers(Component component, string field, float[] numbers)
        {
            var serialized = new SerializedObject(component);
            var property = serialized.FindProperty(field);
            property.arraySize = numbers.Length;
            for (var i = 0; i < numbers.Length; i++) property.GetArrayElementAtIndex(i).floatValue = numbers[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddTubeRack(GameObject visual)
        {
            //Note: measured in the model, in centimeters
            const float bottom = -6.4f, top = 6.4f, lowest = -7.1f, hole = 4.2f, thickness = 0.7f;
            var model = AddPaintedModel(visual, "bottle_test_tube_rack");
            var box = visual.GetComponent<BoxCollider>();
            var size = box.size;
            box.size = new Vector3(size.x, Scale * thickness, size.z);
            box.center = Vector3.up * Scale * thickness / 2;
            var board = AddChild(visual, "Top").AddComponent<BoxCollider>();
            board.size = box.size;
            board.center = Vector3.up * Scale * (top - lowest + thickness / 2);

            visual.AddComponent<SlotGroup>();
            foreach (var x in new[] { -13f, -7.9f, -2.8f, 2.3f, 7.4f, 12.5f })
                AddSlot(visual, "Hole", model.transform.localPosition + Scale * new Vector3(x, bottom, 0), ToolSlot.ToolKind.Container,
                    Scale * hole);
            visual.AddComponent<ToolRack>();
        }

        private static void AddIronStand(GameObject visual)
        {
            //Note: measured in the models, in centimeters. The middle of the plate is the origin.
            const float plateTop = 3.3f, ringHeight = 35, ringMiddle = 1.5f, rodPlace = 14.2f, rodHeight = 61.5f;
            var stand = AddPart(visual, "heating_equipment_iron_stand", new Vector3(0, 5.1f, 12.25f), Quaternion.identity);
            AddPart(visual, "clamp_ring_clamp", new Vector3(-0.75f, ringHeight, 10.6f),
                Quaternion.Euler(0, 180, 0) * Quaternion.Euler(0, 0, 90));
            AddPart(visual, "heating_equipment_clay_triangle", new Vector3(0, ringHeight + 1.2f, ringMiddle), Quaternion.identity);

            var bounds = stand.bounds;
            var box = visual.AddComponent<BoxCollider>();
            box.size = new Vector3(bounds.size.x, Scale * plateTop, bounds.size.z);
            box.center = Vector3.up * Scale * plateTop / 2;
            AddBox("Rod", new Vector3(0, rodHeight / 2, rodPlace), new Vector3(3, rodHeight, 3));
            AddBox("Ring", new Vector3(0, ringHeight, ringMiddle), new Vector3(16, 2, 16));

            visual.AddComponent<SlotGroup>();
            var iron = visual.AddComponent<IronStand>();
            Set(iron, "plate", AddSlot(visual, "Plate", Scale * new Vector3(0, plateTop, ringMiddle), ToolSlot.ToolKind.Burner, 3));
            Set(iron, "ring", AddSlot(visual, "Place", Scale * new Vector3(0, ringHeight + 1.6f, ringMiddle), ToolSlot.ToolKind.Heatable, 3));
            Set(visual.AddComponent<ToolRack>(), "mass", 1800f);

            void AddBox(string name, Vector3 center, Vector3 size)
            {
                var part = AddChild(visual, name).AddComponent<BoxCollider>();
                part.center = Scale * center;
                part.size = Scale * size;
            }
        }

        private static MeshRenderer AddPart(GameObject visual, string name, Vector3 position, Quaternion rotation,
            string modelName = null, Predicate<string> isWanted = null, Vector3 pivot = default)
        {
            var (mesh, materials) = LabModelPainter.Paint(modelName ?? name, name, isWanted ?? (_ => true), pivot);
            var part = AddChild(visual, name);
            part.transform.localPosition = Scale * position;
            part.transform.localRotation = rotation;
            part.transform.localScale = Vector3.one * Scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            return AddRenderer(part, GlassOrder, materials);
        }

        internal static ToolSlot AddSlot(GameObject parent, string name, Vector3 position, ToolSlot.ToolKind kind, float width)
        {
            var slot = AddChild(parent, name).AddComponent<ToolSlot>();
            slot.transform.localPosition = position;
            slot.Setup(kind, width);
            return slot;
        }

        private static Bounds GetSolidBounds(GameObject visual)
        {
            var box = visual.GetComponent<BoxCollider>();
            return new Bounds(box.center, box.size);
        }

        private static void Widen(GameObject visual)
        {
            var box = visual.GetComponent<BoxCollider>();
            box.size = Vector3.Max(box.size, new Vector3(SmallestSide, SmallestSide / 2, 0));
            box.center = new Vector3(box.center.x, box.size.y / 2, box.center.z);
        }

        private static void AddDish(GameObject visual, MeshRenderer body)
        {
            var heap = AddHeap(visual, Bake(visual, body), LiquidOrder);
            Set(visual.AddComponent<SolidHolderBehaviour>(), "solidRenderer", heap);
            AddName(visual, body);
        }

        private static Renderer AddHeap(GameObject visual, VesselShape shape, int order)
        {
            var heap = AddChild(visual, "Solid");
            heap.AddComponent<MeshFilter>().sharedMesh = GetHeap();
            var radius = 0.75f * shape.GetSmallestRadius(shape.Top);
            heap.transform.localPosition = Vector3.up * (shape.Bottom + 0.35f * (shape.Top - shape.Bottom));
            heap.transform.localScale = new Vector3(radius, 0.8f * radius, radius);
            return AddRenderer(heap, order, LabMaterials.Get("LabPowder"));
        }

        private static void AddCrucible(GameObject visual)
        {
            const string model = "heating_equipment_crucible";
            //Note: the real ones are smaller, but it should be easy to look into it
            var body = AddPaintedModel(visual, model, name => name == model, null, 0.6f * Scale);
            var shape = Bake(visual, body);
            var crucible = visual.AddComponent<Crucible>();
            Set(crucible, "body", body);
            Set(crucible, "heap", AddHeap(visual, shape, GlassOrder + 1));
            var flame = AddEffect(visual, "BurnGas", FlameOrder);
            PlaceFlame(flame, shape.Top, 2);
            Set(crucible, "flame", flame);
        }

        // They lie on the table with the tips away from the player
        private static void AddTongs(GameObject visual)
        {
            AddPaintedModel(visual, "heating_equipment_forceps", null, Quaternion.Euler(90, 0, 0), 0.7f * Scale);
            var bounds = GetSolidBounds(visual);
            var place = new Vector3(0, bounds.center.y, bounds.max.z);
            var tongs = visual.AddComponent<Tongs>();
            var piece = AddTip(visual, "Piece", place, new Vector3(0.16f, 0.05f, 0.6f), "Cube.fbx", "LabPowder");
            Set(tongs, "piece", piece);
            Set(tongs, "mass", 80f);
            var flame = AddEffect(visual, "BurnGas", FlameOrder);
            PlaceFlame(flame, 0, 1.5f);
            flame.transform.localPosition += place;
            Set(tongs, "flame", flame);
            Widen(visual);
        }

        // It lies on the table with the loop away from the player
        private static void AddFlameWire(GameObject visual)
        {
            const float length = 0.9f, thickness = 0.035f, loop = 0.13f;
            AddModel(visual, "heating_equipment_stirring_stick", _ => true, _ => LabMaterials.Get("LabGlass"), 0.45f * Scale);
            var stick = visual.transform.GetChild(0);
            stick.localRotation = Quaternion.Euler(90, 0, 0);
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<BoxCollider>());
            var end = GetBounds(stick.GetComponentsInChildren<MeshRenderer>().ToList());
            stick.localPosition += new Vector3(-end.center.x, -end.min.y, -end.center.z);
            var (height, start) = (end.extents.y, end.extents.z);

            var wire = AddTip(visual, "Wire", new Vector3(0, height, start + length / 2), new Vector3(thickness, length / 2, thickness), "Cylinder.fbx", "LabSteel");
            wire.transform.localRotation = Quaternion.Euler(90, 0, 0);
            const int parts = 10;
            var middle = new Vector3(0, height, start + length + loop);
            for (var i = 0; i < parts; i++)
            {
                var turn = Quaternion.Euler(0, 360f * i / parts, 0);
                var part = AddTip(visual, "Loop", middle + turn * Vector3.forward * loop,
                    new Vector3(1.15f * loop * Mathf.PI / parts, thickness, thickness) * 2, "Cube.fbx", "LabSteel");
                part.transform.localRotation = turn;
                part.transform.localScale = new Vector3(2.2f * loop * Mathf.PI / parts, thickness, thickness);
            }

            var box = visual.AddComponent<BoxCollider>();
            var farthest = middle.z + loop;
            box.size = new Vector3(2 * loop, 2 * height, start + farthest);
            box.center = new Vector3(0, height, (farthest - start) / 2);
            var tool = visual.AddComponent<FlameWire>();
            Set(tool, "tip", AddTip(visual, "Salt", middle, new Vector3(0.7f * loop, 0.05f, 0.7f * loop), "Sphere.fbx", "LabPowder"));
            Set(tool, "mass", 12f);
            Widen(visual);
        }

        private static void AddChalk(GameObject visual)
        {
            const float length = 1.2f, radius = 0.11f;
            var stick = AddTip(visual, "Stick", new Vector3(0, radius, 0), new Vector3(2 * radius, length / 2, 2 * radius), "Cylinder.fbx", "LabPaper");
            stick.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var box = visual.AddComponent<BoxCollider>();
            box.size = new Vector3(2 * radius, 2 * radius, length);
            box.center = Vector3.up * radius;
            Set(visual.AddComponent<Chalk>(), "mass", 8f);
            Widen(visual);
        }

        // It stands on its edge, with the end of the paper to the player
        private static void AddLabelRoll(GameObject visual)
        {
            const float radius = 0.55f, width = 0.6f;
            AddRing("Paper", radius, width, "LabPaper");
            AddRing("Core", 0.45f * radius, width + 0.04f, "LabAccent");
            var end = AddTip(visual, "End", new Vector3(0, 0.02f, -0.7f * radius), new Vector3(width, 0.02f, 1.4f * radius), "Cube.fbx", "LabPaper");
            end.transform.localRotation = Quaternion.Euler(-3, 0, 0);
            var box = visual.AddComponent<BoxCollider>();
            box.size = new Vector3(width + 0.04f, 2 * radius, 2.4f * radius);
            box.center = new Vector3(0, radius, -0.2f * radius);
            var roll = visual.AddComponent<LabelRoll>();
            Set(roll, "mass", 60f);
            Set(roll, "labelPrefab", SaveLabel());
            Widen(visual);

            void AddRing(string name, float size, float length, string material)
            {
                var ring = AddTip(visual, name, Vector3.up * radius, new Vector3(2 * size, length / 2, 2 * size), "New-Cylinder.fbx", material);
                ring.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
        }

        /// <summary> A label without a place, the player writes on it </summary>
        private static Sticker SaveLabel()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LabelPath)!);
            SavePrefab(LabelPath, "Label", root => Set(AddLabelParts(root), "isFree", true));
            return AssetDatabase.LoadAssetAtPath<GameObject>(LabelPath).GetComponent<Sticker>();
        }

        private static Sticker AddLabelParts(GameObject label)
        {
            var paper = AddChild(label, "Paper");
            var filter = paper.AddComponent<MeshFilter>();
            AddRenderer(paper, GlassOrder, LabMaterials.Get("LabPaper"));
            var text = AddText(paper, "Text", 3);
            text.text = "";
            text.color = new Color(0.1f, 0.1f, 0.14f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.5f;
            text.fontSizeMax = 3;
            var sticker = label.AddComponent<Sticker>();
            Set(sticker, "paper", filter);
            Set(sticker, "text", text);
            return sticker;
        }

        /// <summary>
        /// A label at the front of a tool.
        /// </summary>
        /// <param name="visual"> The tool </param>
        /// <param name="parts"> What the label is on </param>
        /// <param name="height"> Of its middle, as a part of the height of the tool </param>
        /// <param name="size"> It is made smaller if there is no room </param>
        /// <param name="angle"> Around the tool, 180 is its front </param>
        /// <returns> Null if there is no room at all </returns>
        internal static Sticker AddSticker(GameObject visual, IEnumerable<MeshFilter> parts, float height, Vector2 size, float angle = 180)
        {
            var box = visual.GetComponent<BoxCollider>();
            var surface = LabelSurface.Of(visual.transform, parts);
            var direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
            var start = height * box.size.y * Vector3.up + 2 * box.size.z * direction;
            if (!surface.TryHit(new Ray(start, -direction), 4 * box.size.z, out var point, out var normal) ||
                !surface.TryCover(point, normal, Vector3.up, size, out var shape)) return null;

            var sticker = AddLabelParts(AddChild(visual, "Label"));
            sticker.transform.SetPositionAndRotation(shape.Pose.position, shape.Pose.rotation);
            Set(sticker, "shape", shape);
            return sticker;
        }

        internal static MeshRenderer AddTip(GameObject visual, string name, Vector3 place, Vector3 size, string mesh, string material)
        {
            var part = AddChild(visual, name);
            part.transform.localPosition = place;
            part.transform.localScale = size;
            part.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>(mesh);
            return AddRenderer(part, GlassOrder, LabMaterials.Get(material));
        }

        /// <summary>
        /// Stand the model on the table, and put a collider around it.
        /// </summary>
        internal static List<MeshRenderer> AddModel(GameObject visual, string modelName, Predicate<Transform> isWanted,
            Func<Material, Material> getMaterial, float scale = Scale)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(LabModelPainter.ModelFolder + modelName + ".fbx");
            if (asset == null) throw new FileNotFoundException("There is no model with this name", modelName);

            MakeReadable(asset);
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

            StandOnTable(visual, model, parts, scale);
            return parts;
        }

        //Note: the player can stick labels on it, and they follow its surface
        private static void MakeReadable(GameObject model)
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(model)) is not ModelImporter { isReadable: false } importer) return;
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        private static MeshRenderer AddPaintedModel(GameObject visual, string modelName, Predicate<string> isWanted = null,
            Quaternion? rotation = null, float scale = Scale)
        {
            var (mesh, materials) = LabModelPainter.Paint(modelName, modelName, isWanted ?? (_ => true), Vector3.zero);
            var model = AddChild(visual, "Model");
            model.transform.localRotation = rotation ?? Quaternion.identity;
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = AddRenderer(model, GlassOrder, materials);
            StandOnTable(visual, model.transform, new List<MeshRenderer> { renderer }, scale);
            return renderer;
        }

        private static void StandOnTable(GameObject visual, Transform model, List<MeshRenderer> parts, float scale)
        {
            model.localScale = Vector3.one * scale;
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

        private static float GetExactCapacity(VesselShape shape)
        {
            return Vessel.FullPart * shape.Volume / (Scale * Scale * Scale) / CubicCentimetersPerLiter;
        }

        private static float GetCapacity(VesselShape shape)
        {
            var liters = GetExactCapacity(shape);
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

        private static void AddName(GameObject visual, MeshRenderer body, float angle = 180)
        {
            var parts = new[] { body.GetComponent<MeshFilter>() };
            var size = new Vector2(1.7f, 0.75f);
            //Note: beside marks, it must not go around a narrow glass
            if (angle != 180 && visual.GetComponent<Vessel>().Shape is var shape)
                size.x = Mathf.Min(size.x, 1.8f * shape.GetSmallestRadius(Mathf.Lerp(shape.Bottom, shape.Top, LabelHeights[0])));
            var label = LabelHeights.Select(height => AddSticker(visual, parts, height, size, angle))
                .FirstOrDefault(sticker => sticker != null);
            Set(visual.AddComponent<NamePlugin>(), "label", label);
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

        internal static void SetAll(Component component, string field, UnityEngine.Object[] items)
        {
            var serialized = new SerializedObject(component);
            var property = serialized.FindProperty(field);
            property.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
