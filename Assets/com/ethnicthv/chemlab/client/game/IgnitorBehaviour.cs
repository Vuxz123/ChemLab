using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using UnityEngine;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine.VFX;

namespace com.ethnicthv.chemlab.client.game
{
    public class IgnitorBehaviour : MonoBehaviour, IInteractable, IPluggable, IFlame, IControlPanel, IHandTool,
        IUsePoint, IHasMass
    {
        // In grams
        private const float Mass = 500;
        private const float FlameHeight = 1.2f;

        // Where a wire is held, inside of the flame
        private const float FlameMiddle = 0.7f;

        // With enough air, the flame is blue
        private static readonly Color CleanColor = new(0.3f, 0.55f, 1);

        [SerializeField] private VisualEffect flame;

        // How fast it changes, per second
        private const float TintSpeed = 6;

        // How much larger the flame gets with a salt in it
        private const float TintGrowth = 0.7f;

        // Where its picture starts, as a part of its size
        private const float FlameStart = 0.32f;

        private FlameDisplay _display;
        private Color _tint = CleanColor;
        private Color _shownTint = CleanColor;
        private float _strength;
        private float _shownStrength;
        private Vector3 _flameSize;
        private Vector3 _flamePlace;

        public bool IsLit { get; private set; }

        public List<IInteractablePlugin> Plugins { get; } = new();

        private IPluggable _pluggable => this;

        private void Awake()
        {
            _pluggable.TryAddAllPlugins(gameObject);
            _flameSize = flame.transform.localScale;
            _flamePlace = flame.transform.localPosition;
        }

        private void Start()
        {
            flame.gameObject.SetActive(IsLit);
            _display = new FlameDisplay(transform, flame.transform);
        }

        private void Update()
        {
            var rest = Mathf.Exp(-TintSpeed * Time.deltaTime);
            _shownTint = Color.Lerp(_tint, _shownTint, rest);
            _shownStrength = Mathf.Lerp(_strength, _shownStrength, rest);
            var growth = TintGrowth * _shownStrength;
            flame.transform.localScale = _flameSize * (1 + growth);
            //Note: it still starts at the burner
            flame.transform.localPosition = _flamePlace + Vector3.down * (FlameStart * _flameSize.y * growth);
            FlameDisplay.SetColor(flame, _shownTint);
            if (IsLit) _display.Show(_shownTint);
            else _display.Hide();
            _tint = CleanColor;
            _strength = 0;
        }

        public void Tint(Color color, float strength)
        {
            _tint = Color.Lerp(CleanColor, color, strength);
            _strength = strength;
        }

        public string GetOperation(int control)
        {
            return IsLit ? "Put out" : "Light";
        }

        public void Operate(int control)
        {
            IsLit = !IsLit;
            flame.gameObject.SetActive(IsLit);
            if (!IsLit) return;
            flame.Play();
            LabSound.Play(EffectAssets.Instance.ignite, transform.position);
        }

        public Vector3 GetUsePoint(HandPose pose)
        {
            return ToolPlace.GetTop(gameObject) + Vector3.up * (pose == HandPose.Dip ? FlameMiddle : FlameHeight);
        }

        public string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Over;
            return IsLit && target.GetComponentInParent<IIgnitable>() != null ? "Light the gas" : null;
        }

        public string Use(GameObject target, float seconds, float usedSeconds)
        {
            target.GetComponentInParent<IIgnitable>().Ignite();
            return null;
        }

        public void EndUse()
        {
        }

        public float GetMass()
        {
            return Mass;
        }

        public void OnInteract()
        {
            _pluggable.ForEachPlugin(p => p.OnInteract());
        }

        public List<(string name, Action onClick)> GetOptions()
        {
            var options = new List<(string name, Action onClick)>();
            
            _pluggable.ForEachPlugin(p => p.OnGetOptions(ref options));
            
            return options;
        }

        public void OnHover()
        {
            _pluggable.ForEachPlugin(p => p.OnHover());
        }

        public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel()
        {
            return (null, null);
        }

        public Transform GetMainTransform()
        {
            return transform.parent;
        }

        public void OnDrop(GameObject other)
        {
            _pluggable.ForEachPlugin(p => p.OnDrop(other));
        }

        public List<(string name, Action onClick)> GetDropOptions(GameObject other)
        {
            if (other.TryGetComponent(typeof(IIgnitable), out var ignitable))
            {
                return new List<(string name, Action onClick)>
                {
                    ("Ignite", () => ((IIgnitable) ignitable).Ignite())
                };
            }
            
            return null;
        }
    }
}