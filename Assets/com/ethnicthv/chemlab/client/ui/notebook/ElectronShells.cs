using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The electrons of an atom, on a ring for each shell.
    /// </summary>
    [UxmlElement]
    public partial class ElectronShells : VisualElement
    {
        // In the units of the panel
        private const float NucleusRadius = 26;
        private const float ElectronRadius = 4.5f;
        private const float WidestGap = 36;
        private const float RingWidth = 1.5f;
        private const float RingOpacity = 0.35f;

        /// <summary> How many there are in each shell, the inner one first </summary>
        public IReadOnlyList<int> Shells { get; private set; } = Array.Empty<int>();

        public ElectronShells()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Show(IReadOnlyList<int> shells)
        {
            Shells = shells;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (Shells.Count == 0) return;
            var center = contentRect.center;
            var room = Mathf.Min(contentRect.width, contentRect.height) / 2 - ElectronRadius - NucleusRadius;
            var gap = Mathf.Min(WidestGap, room / Shells.Count);
            var painter = context.painter2D;
            var color = resolvedStyle.color;
            painter.fillColor = color;
            color.a = RingOpacity;
            painter.strokeColor = color;
            painter.lineWidth = RingWidth;
            for (var i = 0; i < Shells.Count; i++)
            {
                var radius = NucleusRadius + gap * (i + 1);
                painter.BeginPath();
                painter.Arc(center, radius, 0, 360);
                painter.Stroke();
                for (var j = 0; j < Shells[i]; j++)
                {
                    var angle = 2 * Mathf.PI * j / Shells[i];
                    painter.BeginPath();
                    painter.Arc(center + radius * new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)), ElectronRadius, 0, 360);
                    painter.Fill();
                }
            }
        }
    }
}
