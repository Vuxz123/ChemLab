using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Draws the images of the notebook interface. They are grey or white, the styles give them their color.
    /// </summary>
    public static class NotebookImages
    {
        private const string Folder = "Assets/com/ethnicthv/assets/ui-toolkit/Images/";
        private const float GrainStrength = 0.03f;

        public static void Build()
        {
            Draw("Grain", 256, 256, Grain(256));
            Draw("Label", 128, 128, Label);
            Draw("Hole", 112, 176, Hole);
            Draw("Search", 64, 64, Search);
            Draw("Check", 64, 64, Check);
        }

        private static Func<Vector2, Color> Grain(int size)
        {
            var random = new Random(7);
            var values = new float[size, size];
            for (var i = 0; i < size; i++)
            for (var j = 0; j < size; j++) values[i, j] = (float)random.NextDouble();
            //Note: the neighbors wrap around, so that the image can be repeated
            return point =>
            {
                var (x, y) = ((int)point.x, (int)point.y);
                var sum = 0f;
                for (var i = 0; i < 3; i++)
                for (var j = 0; j < 2; j++) sum += values[(x + i) % size, (y + j) % size];
                return Gray(1 - GrainStrength * sum / 6, 1);
            };
        }

        // Cut corners, and a thin line inside
        private static Color Label(Vector2 point)
        {
            var distance = GetCutBox(point, 64, 64, 14);
            var line = Cover(Mathf.Abs(distance + 9) - 1.2f);
            return Gray(Mathf.Lerp(1, 0.62f, line), Cover(distance));
        }

        private static Color Hole(Vector2 point)
        {
            var distance = Vector2.Distance(point, new Vector2(56, 88)) - 19;
            var edge = Mathf.Clamp01((point.y - 69) / 38);
            return Gray(Mathf.Lerp(0.42f, 0.3f, edge), Cover(distance));
        }

        private static Color Search(Vector2 point)
        {
            var ring = Mathf.Abs(Vector2.Distance(point, new Vector2(26, 38)) - 18) - 3.5f;
            return Gray(1, Cover(Mathf.Min(ring, GetLine(point, new Vector2(40, 24), new Vector2(56, 8)) - 4.5f)));
        }

        // Not quite straight, as if it were drawn by hand
        private static Color Check(Vector2 point)
        {
            var distance = Mathf.Min(GetLine(point, new Vector2(10, 32), new Vector2(25, 13)),
                GetLine(point, new Vector2(25, 13), new Vector2(56, 55)));
            return Gray(1, Cover(distance - 5));
        }

        private static float GetCutBox(Vector2 point, float halfWidth, float halfHeight, float cut)
        {
            var x = Mathf.Abs(point.x - halfWidth) - halfWidth + 1;
            var y = Mathf.Abs(point.y - halfHeight) - halfHeight + 1;
            return Mathf.Max(Mathf.Max(x, y), (x + y + cut) / Mathf.Sqrt(2));
        }

        private static float GetLine(Vector2 point, Vector2 start, Vector2 end)
        {
            var part = Mathf.Clamp01(Vector2.Dot(point - start, end - start) / (end - start).sqrMagnitude);
            return Vector2.Distance(point, Vector2.Lerp(start, end, part));
        }

        private static float Cover(float distance) => Mathf.Clamp01(0.5f - distance);

        private static Color Gray(float value, float alpha) => new(value, value, value, alpha);

        private static void Draw(string name, int width, int height, Func<Vector2, Color> getColor)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (var x = 0; x < width; x++)
            for (var y = 0; y < height; y++) texture.SetPixel(x, y, getColor(new Vector2(x + 0.5f, y + 0.5f)));
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Folder + name + ".png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(Folder + name + ".png");

            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + name + ".png");
            importer.textureType = TextureImporterType.GUI;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = name == "Grain" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
    }
}
