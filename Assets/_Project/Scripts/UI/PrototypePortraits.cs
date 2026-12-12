using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private readonly Dictionary<string, Sprite[]> _portraits = new Dictionary<string, Sprite[]>();
        private static readonly int[] IdleCycle = { 0, 0, 1, 2, 0, 0 };

        private bool Portrait(VisualElement parent, string id, CombatReplay.Piece piece = null)
        {
            if (!_portraits.TryGetValue(id, out var frames))
            {
                frames = new Sprite[5];
                for (int i = 0; i < frames.Length; i++)
                    frames[i] = Resources.Load<Sprite>($"PrototypeUnits/{id}_{i}");
                _portraits.Add(id, frames);
            }
            if (frames[0] == null) return false;

            var image = Add(parent, new Image { pickingMode = PickingMode.Ignore }, "badge");
            image.style.flexShrink = 0;
            // Horloge commune pour poursuivre le cycle quand DrawFrame reconstruit les cases.
            void Idle()
            {
                int tick = Mathf.FloorToInt(UnityEngine.Time.unscaledTime * 8);
                var sprite = frames[IdleCycle[tick % IdleCycle.Length]];
                image.sprite = sprite != null ? sprite : frames[0];
            }
            Idle();
            int pose = piece?.Hit == true ? 4 : piece?.Acting == true ? 3 : 0;
            if (pose != 0 && frames[pose] != null) image.sprite = frames[pose];
            if (piece?.Dead != true)
                image.schedule.Execute(Idle).Every(125).StartingIn(pose == 4 ? 85 : pose == 3 ? 180 : 125);
            return true;
        }
    }
}
