using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// What the notebook interface needs from the laboratory around it.
    /// </summary>
    public class NotebookPorts
    {
        /// <summary> By the name of its file </summary>
        public Func<string, VisualTreeAsset> GetScreen;
        public ITranslator Translator;

        /// <summary> What the camera of the molecules turns around </summary>
        public Transform CameraBox;
        public Camera MoleculeCamera;

        public Func<IEnumerable<ToolChoice>> GetTools;
        public Func<Molecule, IReadOnlyList<BottleChoice>> FindBottles;
        public Func<IMixtureContainer, string> GetVesselName;
        public IScreenModes ScreenModes;
        public Action StartAgain;
        public Action Quit;
    }
}
