using TMPro;
using UnityEngine;

public class RecoveryCountdownUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FailureSystem failureSystem;
    [SerializeField] private TMP_Text countdownText;

    [SerializeField] private OffscreenKaliIndicator indicator;

    private void Start()
    {
        if (indicator == null) return;
        indicator.Bind(failureSystem.RecoveringPlayer);
        indicator.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        bool isRecovering = failureSystem.IsRecovering;
        countdownText.enabled = isRecovering;
        if (isRecovering)
            countdownText.text = "RECOVER  " + failureSystem.RecoveryTimer.ToString("F2") + "s";

        if (indicator == null) return;
        var player = failureSystem.RecoveringPlayer;
        bool show = isRecovering && player.GameplayCamera != null &&
            player.DistanceBehindCamera > 0f;
        indicator.gameObject.SetActive(show);
        if (show) indicator.Refresh();
    }

    private void Awake()
    {
        countdownText.enabled = false;
    }

}
