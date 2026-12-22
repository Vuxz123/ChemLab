using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Draws the liquid of a container with a filler sprite, which is created when it is first needed.
    /// </summary>
    public class LiquidDisplay
    {
        private const float UpperBound = 0.797f;

        private static readonly int FillThreshold = Shader.PropertyToID("_FillThreshold");
        private static readonly int Fill = Shader.PropertyToID("_Fill");
        private static readonly int FillerUpperBound = Shader.PropertyToID("_FillUpperBound");

        private readonly GameObject _fillerPrefab;
        private readonly Transform _parent;
        private SpriteRenderer _filler;

        public LiquidDisplay(GameObject fillerPrefab, Transform parent)
        {
            _fillerPrefab = fillerPrefab;
            _parent = parent;
        }

        public void Show(float fillAmount, Color color)
        {
            if (_filler == null)
            {
                _filler = Object.Instantiate(_fillerPrefab, _parent).GetComponent<SpriteRenderer>();
            }

            _filler.material.SetFloat(FillThreshold, 0);
            _filler.material.SetFloat(Fill, fillAmount);
            _filler.material.SetFloat(FillerUpperBound, UpperBound);
            _filler.color = color;
            _filler.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (_filler == null) return;
            _filler.material.SetFloat(Fill, 0);
            _filler.gameObject.SetActive(false);
        }
    }
}
