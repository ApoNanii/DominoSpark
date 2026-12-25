using System;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Clean, disabled-by-default monetization hook facade matching the studio brief:
    /// OnHintRequested(), OnOrganizeAllRequested(), OnOutOfMoves(), OnLevelComplete().
    /// While monetizationEnabled == false, no ad/IAP SDK blocks play and gameplay callbacks
    /// execute cleanly for MVP verification.
    /// </summary>
    public class MonetizationHooks : MonoBehaviour
    {
        [Header("Future Monetization Switch (Disabled for MVP)")]
        [SerializeField] private bool monetizationEnabled = false;

        public bool IsMonetizationEnabled => monetizationEnabled;

        public int HintCallCount { get; private set; }
        public int OrganizeAllCallCount { get; private set; }
        public int OutOfMovesCallCount { get; private set; }
        public int LevelCompleteCallCount { get; private set; }

        public event Action HintGranted;
        public event Action OrganizeAllGranted;
        public event Action ExtraMovesGranted;
        public event Action LevelCompleteNotified;

        public void OnHintRequested()
        {
            HintCallCount++;
            if (monetizationEnabled)
            {
                // Future Rewarded Ad / Coin sink hook goes here before invoking HintGranted
                return;
            }
            HintGranted?.Invoke();
        }

        public void OnOrganizeAllRequested()
        {
            OrganizeAllCallCount++;
            if (monetizationEnabled)
            {
                // Future Rewarded Ad / IAP Booster hook goes here
                return;
            }
            OrganizeAllGranted?.Invoke();
        }

        public void OnOutOfMoves()
        {
            OutOfMovesCallCount++;
            if (monetizationEnabled)
            {
                // Future Rewarded Continue offer hook goes here
                return;
            }
        }

        public void RequestExtraMovesContinue()
        {
            OnOutOfMoves();
            if (!monetizationEnabled)
            {
                ExtraMovesGranted?.Invoke();
            }
        }

        public void OnLevelComplete()
        {
            LevelCompleteCallCount++;
            if (monetizationEnabled)
            {
                // Future Interstitial / Rewarded x2 Multiplier hook goes here
                return;
            }
            LevelCompleteNotified?.Invoke();
        }
    }
}
