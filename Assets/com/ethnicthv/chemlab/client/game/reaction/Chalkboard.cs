using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.reaction
{
    /// <summary>
    /// Shows the reactions of a vessel as equations, and goes on with it while it reacts. It is written with a chalk and
    /// wiped by hand. What the player still has to find out is only a question mark.
    /// </summary>
    public class Chalkboard : MonoBehaviour, IOperable, IUsePoint
    {
        // Of a reaction that is over
        private const float WeakStrength = 0.5f;
        private const float IonicStrength = 0.8f;
        private const float WritingVolume = 0.5f;

        [SerializeField] private ChalkLine title;
        [Tooltip("The whole equations, from the top")]
        [SerializeField] private ChalkLine[] lines;
        [Tooltip("The equations with only the ions, below the others")]
        [SerializeField] private ChalkLine[] ionicLines;

        private readonly BoardPage _page = new();
        private Component _owner;
        private ReactionLog _reactions;
        private string _name;
        private LoopSound _sound;

        public BoardPage Page => _page;

        /// <summary> The name of the vessel, null if there is nothing on the board </summary>
        public string Subject => _name;

        public void Follow(ReactionSpot spot)
        {
            Follow(spot.Name, spot.Owner, spot.Reactions);
        }

        public void Follow(string subject, Component owner, ReactionLog reactions)
        {
            Wipe();
            (_name, _owner, _reactions) = (subject, owner, reactions);
            Show();
        }

        private void Wipe()
        {
            (_name, _owner, _reactions) = (null, null, null);
            _page.Clear();
            Show();
        }

        public string GetOperation() => _name == null ? null : "Wipe the board";

        public void Operate()
        {
            Wipe();
            LabSound.Play(EffectAssets.Instance.grains, transform.position, 0.4f);
        }

        public Vector3 GetUsePoint(HandPose pose) => transform.position - transform.forward;

        private void Update()
        {
            //Note: the vessel can be deleted, but what is written stays
            if (_owner == null) _reactions = null;
            if (_name != null) Show();

            var isWriting = lines.Concat(ionicLines).Append(title).Any(line => line.IsWriting);
            if (_sound == null && !isWriting) return;
            if (_sound == null) _sound = LoopSound.Create(transform, EffectAssets.Instance.chalk);
            _sound.Volume = isWriting ? WritingVolume : 0;
        }

        private void Show()
        {
            _page.Update(_reactions == null ? new ReactionLog.Entry[0] : _reactions.Entries);
            title.Write(_name == null ? "" : _page.IsRunning ? $"{_name}: reacting now" : $"{_name}: the reaction is over");
            for (var i = 0; i < lines.Length; i++)
            {
                var row = _page.Rows[i];
                var strength = row is { IsRunning: false } ? WeakStrength : 1;
                var text = row?.Text ?? default;
                lines[i].Write(row == null ? "" : lines[i].Join(text.Reactants, text.Products, text.Condition));
                lines[i].SetStrength(strength);
                //Note: the ions tell a weak acid from a strong one
                ionicLines[i].Write(row?.Equation.Ionic is { } ionic && !text.IsHidden ? ionicLines[i].Join(ionic.Reactants, ionic.Products, "") : "");
                ionicLines[i].SetStrength(IonicStrength * strength);
            }
        }
    }
}
