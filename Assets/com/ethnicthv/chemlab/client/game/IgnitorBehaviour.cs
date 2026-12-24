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

        private static readonly Color LightColor = new(1, 0.72f, 0.4f);

        [SerializeField] private VisualEffect flame;

        private FlameDisplay _display;

        public bool IsLit { get; private set; }

        public List<IInteractablePlugin> Plugins { get; } = new();

        private IPluggable _pluggable => this;

        private void Awake()
        {
            _pluggable.TryAddAllPlugins(gameObject);
        }

        private void Start()
        {
            flame.gameObject.SetActive(IsLit);
            _display = new FlameDisplay(transform, flame.transform);
        }

        private void Update()
        {
            if (IsLit) _display.Show(LightColor);
            else _display.Hide();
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
            return ToolPlace.GetTop(gameObject) + Vector3.up * FlameHeight;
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