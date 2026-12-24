using com.ethnicthv.chemlab.client.game.device;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// The clock at the front wall, above the chalkboard.
    /// </summary>
    public static partial class LabRoomBuilder
    {
        private const float ClockRadius = 3.4f;
        private const float ClockDepth = 0.5f;
        private static readonly Vector3 ClockMiddle = new(17, 27.2f, Front);
        private static readonly Vector2 ClockDisplaySize = new(8.6f, 3.4f);

        //Note: as for all furniture, its front is at the negative z
        private static void AddClock(GameObject room)
        {
            var clock = LabToolBuilder.AddChild(room, "Clock");
            clock.transform.localPosition = ClockMiddle;
            clock.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var rim = AddDisc("Rim", "LabPlastic", ClockRadius, ClockDepth);
            AddDisc("Dial", "LabPaper", ClockRadius - 0.3f, ClockDepth + 0.05f);

            const float front = -ClockDepth - 0.06f;
            for (var hour = 1; hour <= 12; hour++)
            {
                var turn = Quaternion.Euler(0, 0, -30 * hour);
                AddPlate(clock, "Mark", new Vector3(0.12f, hour % 3 == 0 ? 0.5f : 0.3f), turn * Vector3.up * (ClockRadius - 0.6f) + Vector3.forward * front)
                    .localRotation = turn;
                var number = LabToolBuilder.AddText(clock, "Number", 9);
                number.rectTransform.sizeDelta = Vector2.one;
                number.transform.localPosition = turn * Vector3.up * (ClockRadius - 1.25f) + Vector3.forward * (front - 0.02f);
                number.textWrappingMode = TextWrappingModes.NoWrap;
                number.text = hour.ToString();
                number.color = LabMaterials.Get("LabPlastic").color * 0.5f + Color.black * 0.5f;
                number.sortingOrder = 0;
            }

            var hourHand = AddHand("Hour Hand", "LabPlastic", new Vector2(0.3f, 1.9f), front - 0.05f);
            var minuteHand = AddHand("Minute Hand", "LabPlastic", new Vector2(0.18f, 2.7f), front - 0.1f);
            var secondHand = AddHand("Second Hand", "LabAccent", new Vector2(0.08f, 2.9f), front - 0.15f);

            var display = AddBox(clock, "Display", "LabPlastic", new Vector3(ClockRadius + 1 + ClockDisplaySize.x / 2, 0, -0.2f),
                new Vector3(ClockDisplaySize.x, ClockDisplaySize.y, 0.4f));
            var text = AddMachineText(display, new Vector3(0, 0, -0.23f), ClockDisplaySize - new Vector2(0.6f, 0.4f), 11);

            var box = clock.AddComponent<BoxCollider>();
            box.size = new Vector3(2 * ClockRadius, 2 * ClockRadius, ClockDepth);
            box.center = Vector3.back * ClockDepth / 2;
            var wallClock = clock.AddComponent<WallClock>();
            LabToolBuilder.Set(wallClock, "hourHand", hourHand);
            LabToolBuilder.Set(wallClock, "minuteHand", minuteHand);
            LabToolBuilder.Set(wallClock, "secondHand", secondHand);
            LabToolBuilder.Set(wallClock, "display", text);
            LabToolBuilder.Set(wallClock, "visiblePart", rim);
            AddLandmark(clock, "Clock");

            Transform AddDisc(string name, string material, float radius, float depth)
            {
                var disc = LabToolBuilder.AddTip(clock, name, Vector3.back * depth / 2, new Vector3(2 * radius, depth / 2, 2 * radius), "New-Cylinder.fbx", material);
                disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
                return disc.transform;
            }

            Transform AddHand(string name, string material, Vector2 size, float z)
            {
                var hand = LabToolBuilder.AddChild(clock, name);
                hand.transform.localPosition = Vector3.forward * z;
                AddPlate(hand, "Plate", size, Vector3.up * (size.y / 2 - 0.4f), material);
                return hand.transform;
            }

            Transform AddPlate(GameObject parent, string name, Vector2 size, Vector3 position, string material = "LabPlastic")
            {
                var plate = LabToolBuilder.AddTip(parent, name, position, new Vector3(size.x, size.y, 0.03f), "Cube.fbx", material);
                return plate.transform;
            }
        }
    }
}
