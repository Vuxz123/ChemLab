using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// The materials of the furniture and the machines, with textures that are made here.
    /// </summary>
    public static class LabMaterials
    {
        private const string MaterialFolder = "Assets/com/ethnicthv/assets/material/";
        private const string TextureFolder = "Assets/com/ethnicthv/assets/images/lab/";
        private const int TextureSize = 512;

        // Of the texture coordinates of painted models and of the room: one unit is one meter.
        private static readonly (string Name, Color Color, float Smoothness, string Texture, float Tiling)[] Solids =
        {
            ("LabWood", new Color(0.80f, 0.64f, 0.46f), 0.3f, "Wood", 1),
            ("LabDoorWood", new Color(0.55f, 0.38f, 0.25f), 0.35f, "Wood", 0.7f),
            ("LabFront", new Color(0.70f, 0.80f, 0.82f), 0.4f, null, 1),
            ("LabCountertop", new Color(0.30f, 0.33f, 0.36f), 0.55f, "Speckles", 2),
            ("LabFloor", new Color(0.82f, 0.83f, 0.80f), 0.45f, "Tiles", 1),
            ("LabWall", new Color(0.90f, 0.91f, 0.87f), 0.1f, null, 1),
            ("LabCeiling", new Color(0.95f, 0.95f, 0.95f), 0.05f, null, 1),
            ("LabSteel", new Color(0.68f, 0.71f, 0.74f), 0.7f, null, 1),
            ("LabBrass", new Color(0.80f, 0.62f, 0.30f), 0.65f, null, 1),
            ("LabMachine", new Color(0.88f, 0.89f, 0.87f), 0.45f, null, 1),
            ("LabAccent", new Color(0.16f, 0.42f, 0.62f), 0.45f, null, 1),
            ("LabPlastic", new Color(0.17f, 0.18f, 0.20f), 0.4f, null, 1),
            ("LabRubber", new Color(0.10f, 0.10f, 0.10f), 0.1f, null, 1),
            ("LabPorcelain", new Color(0.96f, 0.95f, 0.91f), 0.8f, null, 1),
            ("LabRed", new Color(0.78f, 0.10f, 0.09f), 0.6f, null, 1),
            ("LabCloth", new Color(0.93f, 0.95f, 0.97f), 0.05f, null, 1),
            ("LabPaper", new Color(0.98f, 0.97f, 0.92f), 0.05f, null, 1),
            ("LabBoard", new Color(0.17f, 0.31f, 0.26f), 0.1f, "Smudges", 0.4f)
        };

        private static readonly (string Name, Color Color)[] Lights =
        {
            ("LabLamp", new Color(1, 0.99f, 0.95f)),
            ("LabSky", new Color(0.62f, 0.81f, 0.94f))
        };

        public static Material Get(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + name + ".mat");
            return material != null ? material : throw new FileNotFoundException("There is no material with this name", name);
        }

        public static void BuildAll()
        {
            Directory.CreateDirectory(TextureFolder);
            SaveTexture("Wood", GetWood);
            SaveTexture("Speckles", GetSpeckles);
            SaveTexture("Tiles", GetTiles);
            SaveTexture("Smudges", GetSmudges);
            SaveTexture("Chalk", GetChalk);
            foreach (var (name, color, smoothness, texture, tiling) in Solids)
            {
                var material = Save(name, "Universal Render Pipeline/Lit", color);
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_Metallic", 0);
                material.mainTexture = texture == null
                    ? null
                    : AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + texture + ".png");
                material.mainTextureScale = Vector2.one * tiling;
            }

            foreach (var (name, color) in Lights) Save(name, "Universal Render Pipeline/Unlit", color);
            AssetDatabase.SaveAssets();
        }

        internal static Material Save(string name, string shader, Color color)
        {
            var path = MaterialFolder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <param name="name">The name of the file</param>
        /// <param name="getBrightness">The brightness at a place, both from 0 to 1. The color comes from the material.</param>
        private static void SaveTexture(string name, Func<float, float, float> getBrightness)
        {
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGB24, false);
            for (var y = 0; y < TextureSize; y++)
            for (var x = 0; x < TextureSize; x++)
            {
                var brightness = getBrightness((float)x / TextureSize, (float)y / TextureSize);
                texture.SetPixel(x, y, new Color(brightness, brightness, brightness));
            }

            var path = TextureFolder + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        // The grain runs along x, in eight boards.
        private static float GetWood(float x, float y)
        {
            const int boards = 8;
            var board = Mathf.Floor(y * boards);
            var edge = Mathf.Abs(y * boards - board - 0.5f) * 2;
            var grain = GetNoise(x + board * 0.37f, y, 3, 60) * 0.6f + GetNoise(x, y, 8, 150) * 0.4f;
            var tone = 0.9f + 0.08f * Mathf.Repeat(board * 0.618f, 1);
            return tone * (0.82f + 0.18f * grain) * (edge > 0.97f ? 0.8f : 1);
        }

        private static float GetSpeckles(float x, float y)
        {
            var fine = GetNoise(x, y, 180, 180);
            return 0.93f + 0.07f * GetNoise(x, y, 6, 6) - (fine > 0.78f ? 0.1f : 0);
        }

        // Two by two tiles, one of them is half a meter.
        private static float GetTiles(float x, float y)
        {
            var (column, row) = (Mathf.Repeat(x * 2, 1), Mathf.Repeat(y * 2, 1));
            var edge = Mathf.Min(Mathf.Min(column, 1 - column), Mathf.Min(row, 1 - row));
            if (edge < 0.012f) return 0.62f;
            var isDark = (Mathf.FloorToInt(x * 2) + Mathf.FloorToInt(y * 2)) % 2 == 0;
            return (isDark ? 0.93f : 1) * (0.95f + 0.05f * GetNoise(x, y, 24, 24));
        }

        // What a sponge leaves on a board
        private static float GetSmudges(float x, float y)
        {
            return 0.78f + 0.16f * GetNoise(x, y, 3, 5) + 0.06f * GetNoise(x, y, 14, 90);
        }

        // The rough board shows through the chalk
        private static float GetChalk(float x, float y)
        {
            return 0.6f * GetNoise(x, y, 150, 150) + 0.4f * GetNoise(x, y, 50, 50);
        }

        /// <summary>
        /// Smooth noise from 0 to 1 that repeats without a seam.
        /// </summary>
        private static float GetNoise(float x, float y, int columns, int rows)
        {
            var (across, up) = (Mathf.Repeat(x, 1) * columns, Mathf.Repeat(y, 1) * rows);
            var (column, row) = (Mathf.FloorToInt(across), Mathf.FloorToInt(up));
            var (right, top) = (Mathf.SmoothStep(0, 1, across - column), Mathf.SmoothStep(0, 1, up - row));
            float Get(int c, int r) => GetRandom(c % columns, r % rows, columns);
            return Mathf.Lerp(Mathf.Lerp(Get(column, row), Get(column + 1, row), right),
                Mathf.Lerp(Get(column, row + 1), Get(column + 1, row + 1), right), top);
        }

        private static float GetRandom(int column, int row, int seed)
        {
            unchecked
            {
                var hash = (uint)(column * 374761393 + row * 668265263 + seed * 144665);
                hash = (hash ^ (hash >> 13)) * 1274126177;
                return ((hash ^ (hash >> 16)) & 0xffff) / 65535f;
            }
        }
    }
}
