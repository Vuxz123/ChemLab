using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Sends light through a small sample, and tells what is dissolved in it and how much. It does not care about labels,
    /// but leaves it to the player to name what came from an unlabelled jar.
    /// </summary>
    public class OpticalAnalyzer : MonoBehaviour, IControlPanel, IGauge
    {
        // In moles per liter, less is not seen
        private const float Sensitivity = 1e-6f;

        // In grams per liter, more solid lets no light through
        private const float Cloudy = 0.05f;

        [SerializeField] private ToolSlot holder;
        [SerializeField] private TextMeshPro display;
        [Tooltip("In seconds")]
        [SerializeField] private float duration = 5;

        private List<(Molecule Molecule, float Concentration)> _found;
        private readonly SecretContents _contents = new();
        private string _title;
        private float _rest;
        private bool _wasCloudy;
        private LoopSound _sound;

        private bool IsRunning => _rest > 0;

        private IMixtureContainer Sample => holder.IsFree ? null : holder.Tool.GetComponentInChildren<IMixtureContainer>();

        private void OnEnable() => holder.Changed += Forget;
        private void OnDisable() => holder.Changed -= Forget;

        public string GetReading()
        {
            if (IsRunning) return "measuring";
            if (_found != null) return "ready";
            if (_wasCloudy) return "the sample is cloudy";
            if (Sample is not { } sample) return "no sample in it";
            return sample.IsEmpty() ? "the sample is empty" : "sample in it";
        }

        public string GetOperation(int control)
        {
            if (IsRunning) return null;
            if (_found != null) return "Show the result";
            if (Sample is not { } sample) return "Put a small tube with a sample in it first";
            return sample.IsEmpty() ? "The sample is empty" : "Measure";
        }

        public void Operate(int control)
        {
            if (IsRunning) return;
            if (_found != null)
            {
                UIManager.Instance.ContentPanelController.SetupResult(_title, Hide(_found, _contents));
                UIManager.Instance.ContentPanelController.OpenPanel();
                return;
            }

            if (Sample is not { } sample || sample.IsEmpty()) return;
            _wasCloudy = false;
            _rest = duration;
            if (_sound == null) _sound = LoopSound.Create(transform, EffectAssets.Instance.centrifuge);
            _sound.Volume = 0.12f;
            _sound.Pitch = 1.6f;
        }

        /// <returns> What is dissolved, the most first. Null if light does not get through </returns>
        public static List<(Molecule Molecule, float Concentration)> Measure(Mixture sample)
        {
            var molecules = sample.GetMolecules().Select(molecule => (Molecule: molecule, Concentration: sample.GetMoles(molecule))).ToList();
            var grams = molecules.Where(entry => entry.Molecule.IsSolid()).Sum(entry => entry.Concentration * entry.Molecule.GetMass());
            if (grams > Cloudy) return null;
            return molecules.Where(entry => !entry.Molecule.IsSolid() && entry.Concentration >= Sensitivity)
                .OrderByDescending(entry => entry.Concentration).ToList();
        }

        /// <returns> The same, but without a molecule where it would tell what the player has to find out </returns>
        public static List<(Molecule Molecule, float Concentration)> Hide(IEnumerable<(Molecule Molecule, float Concentration)> found, SecretContents contents)
        {
            return found.Select(entry => EquationMask.Tells(entry.Molecule, contents) ? (null, entry.Concentration) : entry).ToList();
        }

        private void Update()
        {
            Run(Time.deltaTime);
            display.text = IsRunning ? $"MEASURING\n{Mathf.CeilToInt(_rest)} s" : _found != null ? "READY" : _wasCloudy ? "TOO CLOUDY" :
                holder.IsFree ? "NO SAMPLE" : "SAMPLE IN";
        }

        /// <summary> Go on measuring for some time </summary>
        public void Run(float seconds)
        {
            if (!IsRunning) return;
            _rest -= seconds;
            if (IsRunning) return;

            if (_sound != null) _sound.Volume = 0;
            var sample = Sample;
            //Note: it could have dried up meanwhile. What lies on the bottom is below the light
            if (sample == null || sample.IsEmpty()) return;
            _contents.Clear();
            _contents.Add(sample.Secrets);
            _found = Measure(sample.GetPourableMixture() ?? sample.GetMixture());
            _wasCloudy = _found == null;
            _title = ToolDescription.GetName(holder.Tool.GetComponentInChildren<IInteractable>());
            LabSound.Play(EffectAssets.Instance.beep, transform.position, 0.7f);
        }

        private void Forget()
        {
            _found = null;
            _wasCloudy = false;
            _rest = 0;
            if (_sound != null) _sound.Volume = 0;
        }
    }
}
