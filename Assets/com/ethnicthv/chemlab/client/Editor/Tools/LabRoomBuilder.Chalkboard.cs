using com.ethnicthv.chemlab.client.game.reaction;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// The chalkboard at the front wall, beside the door of the storeroom.
    /// </summary>
    public static partial class LabRoomBuilder
    {
        private const float ChalkboardWidth = 38;
        private const float ChalkboardHeight = 18.5f;
        private const float ChalkboardThickness = 0.4f;
        private const float ChalkboardFrame = 0.7f;
        private const float TrayDepth = 1.8f;
        private static readonly Vector3 ChalkboardMiddle = new(17, 13, Front);

        //Note: as for all furniture, its front is at the negative z
        private static void AddChalkboard(GameObject room)
        {
            var board = LabToolBuilder.AddChild(room, "Chalkboard");
            board.transform.localPosition = ChalkboardMiddle + Vector3.forward * ChalkboardThickness;
            board.transform.localRotation = Quaternion.Euler(0, 180, 0);
            const float across = (ChalkboardWidth + ChalkboardFrame) / 2, up = (ChalkboardHeight + ChalkboardFrame) / 2;
            AddBox(board, "Board", "LabBoard", Vector3.forward * ChalkboardThickness / 2, new Vector3(ChalkboardWidth, ChalkboardHeight, ChalkboardThickness));
            foreach (var side in new[] { -1, 1 })
            {
                AddBox(board, "Frame", "LabWood", new Vector3(side * across, 0, 0.1f), new Vector3(ChalkboardFrame, ChalkboardHeight + 2 * ChalkboardFrame, 0.7f));
                AddBox(board, "Frame", "LabWood", new Vector3(0, side * up, 0.1f), new Vector3(ChalkboardWidth, ChalkboardFrame, 0.7f));
            }

            var trayTop = -up - ChalkboardFrame / 2;
            AddTrayPart("Tray", new Vector3(0, trayTop - 0.15f, ChalkboardThickness - TrayDepth / 2), new Vector3(ChalkboardWidth, 0.3f, TrayDepth), "LabWood");
            AddTrayPart("Sponge", new Vector3(12, trayTop + 0.35f, -0.4f), new Vector3(2.4f, 0.7f, 1.1f), "LabAccent");

            const float left = -ChalkboardWidth / 2 + 1.2f, top = ChalkboardHeight / 2 - 0.5f, rowHeight = 3.95f;
            var title = AddChalkLine("Title", top, 1.6f, 12, 0);
            var (lines, ionicLines) = (new Object[BoardPage.MaxRows], new Object[BoardPage.MaxRows]);
            for (var i = 0; i < BoardPage.MaxRows; i++)
            {
                var rowTop = top - 2.1f - i * rowHeight;
                //Note: higher than the row, as the condition stands above the arrow
                lines[i] = AddChalkLine("Equation", rowTop + 1.15f, 3.7f, 19, 0);
                ionicLines[i] = AddChalkLine("Ionic Equation", rowTop - 2.45f, 1.6f, 12.5f, 1.2f);
            }

            var chalkboard = board.AddComponent<Chalkboard>();
            LabToolBuilder.Set(chalkboard, "title", title);
            LabToolBuilder.SetAll(chalkboard, "lines", lines);
            LabToolBuilder.SetAll(chalkboard, "ionicLines", ionicLines);
            AddLandmark(board, "Chalkboard");

            void AddTrayPart(string name, Vector3 position, Vector3 size, string material)
            {
                //Note: the chalk is put on it
                AddBox(board, name, material, position, size).layer = LayerMask.NameToLayer(TableLayer);
            }

            ChalkLine AddChalkLine(string name, float lineTop, float height, float fontSize, float indent)
            {
                var text = LabToolBuilder.AddText(board, name, fontSize);
                text.font = ChalkFont.Get();
                text.fontSharedMaterial = text.font.material;
                text.rectTransform.pivot = new Vector2(0, 1);
                text.rectTransform.sizeDelta = new Vector2(ChalkboardWidth - 2.4f - indent, height);
                text.transform.localPosition = new Vector3(left + indent, lineTop, -0.03f);
                text.alignment = TextAlignmentOptions.BottomLeft;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.enableAutoSizing = true;
                text.fontSizeMin = 4;
                text.fontSizeMax = fontSize;
                text.sortingOrder = 0;
                text.text = "";
                return text.gameObject.AddComponent<ChalkLine>();
            }
        }
    }
}
