using com.ethnicthv.assets.input;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.engine;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.hand
{
    /// <summary>
    /// The time of the laboratory in the corner of the view. A key makes it faster from everywhere, so that the player can
    /// stop it at the right moment.
    /// </summary>
    public class TimeHud : MonoBehaviour
    {
        private GameInteract _gameInteract;
        private PlayerController _player;

        private void Awake()
        {
            _gameInteract = new GameInteract();
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void OnEnable() => _gameInteract.Enable();
        private void OnDisable() => _gameInteract.Disable();
        private void OnDestroy() => _gameInteract.Dispose();

        private void Update()
        {
            //Note: not while the player writes something
            if (_player.IsCaptured && _gameInteract.GameEnvironment.Time.WasPressedThisFrame())
            {
                LabTime.ChangeSpeed();
                LabSound.Play(EffectAssets.Instance.click, _player.transform.position, 0.6f);
            }

            UIManager.Instance.Time.Show(LabTime.Format(LabTime.Now), LabTime.DescribeSpeed(TickClock.Speed), LabTime.IsFast);
        }
    }
}
