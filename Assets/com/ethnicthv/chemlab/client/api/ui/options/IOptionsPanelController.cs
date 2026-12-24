using System;
using System.Collections.Generic;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.api.ui.options
{
    public interface IOptionsPanelController : IOpenablePanel, ICloseablePanel
    {
        public void SetupOptions(IReadOnlyList<(string, Action)> options, Vector2 position);

        public bool IsOpen { get; }

        /// <summary>
        /// Whether a point of the screen is on the options.
        /// </summary>
        public bool Contains(Vector2 screenPoint);
    }
}