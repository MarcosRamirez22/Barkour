using UnityEngine;

public class FailureSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private AudioSource barkSource;
    [SerializeField] private AudioClip barkSound;

    [Header("Recovery")]
    [SerializeField] private float recoveryTime = 3f;

    private float recoveryTimer;
    private bool isRecovering;

    public bool IsRecovering => isRecovering;
    public float RecoveryTimer => recoveryTimer;
    public PlayerMovement RecoveringPlayer => playerMovement;

    private void Awake()
    {
        recoveryTimer = recoveryTime;
    }

    private void Update()
    {
        if (RunManager.Instance == null ||
            !RunManager.Instance.IsRunning || Time.deltaTime <= 0f)
        {
            return;
        }

        if (playerMovement.IsOffScreenLeft())
        {
            HandleRecovery();
        }
        else
        {
            ResetRecovery();
        }
    }

    private void HandleRecovery()
    {
        if (!isRecovering)
        {
            isRecovering = true;
            recoveryTimer = recoveryTime;
        }

        float previousTimer = recoveryTimer;
        recoveryTimer -= Time.deltaTime;

        if (recoveryTimer <= 0f)
        {
            recoveryTimer = 0f;
            isRecovering = false;
            RunManager.Instance.FailRun();
            return;
        }

        float oneThird = recoveryTime / 3f;
        float twoThirds = 2f * oneThird;
        bool crossedCue = (previousTimer > twoThirds && recoveryTimer <= twoThirds) ||
                          (previousTimer > oneThird && recoveryTimer <= oneThird);
        if (crossedCue && barkSource && barkSound)
            barkSource.PlayOneShot(barkSound);
    }

    private void ResetRecovery()
    {
        if (!isRecovering)
        {
            return;
        }

        isRecovering = false;
        recoveryTimer = recoveryTime;
    }
}
