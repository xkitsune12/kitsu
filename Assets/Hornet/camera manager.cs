using System.Collections;
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;

public class cameramanager : MonoBehaviour
{
    public static cameramanager instance;

    [SerializeField] private CinemachineCamera[] VirtualCamera;

    [Header("Y.axis fall damping")]
    [SerializeField] private float falldampAmount = 0.25f;
    [SerializeField] private float falldampTime = 0.35f;
    public float FallSpeedDampTimeChange = -15f;

    public bool IsLerpingYDamping { get; private set; }
    public bool LerpedFromPlayerFalling { get; private set; }

    private Coroutine LerpYPanCoroutine;

    private CinemachinePositionComposer Composer;
    private CinemachineCamera currentCamera;
    private float normalPanAmount;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }

        for (int i = 0; i < VirtualCamera.Length; i++)
        {
            if (VirtualCamera[i].enabled)
            {
                currentCamera = VirtualCamera[i];
                Composer = currentCamera.GetComponent<CinemachinePositionComposer>();

                // original damping amount
                if (Composer != null)
                {
                    normalPanAmount = Composer.Damping.y;
                }
            }
        }
    }

    #region Lerp Y damping

    public void LerpYDamping(bool isPlayerFalling)
    {
        if (LerpYPanCoroutine != null)
        {
            StopCoroutine(LerpYPanCoroutine);
        }
        LerpYPanCoroutine = StartCoroutine(LerpYAction(isPlayerFalling));
    }

    private IEnumerator LerpYAction(bool isPlayerFalling)
    {
        if (Composer == null) yield break;

        IsLerpingYDamping = true;

        float startDampAmount = Composer.Damping.y;
        float endDampAmount = 0f;

        if (isPlayerFalling)
        {
            endDampAmount = falldampAmount;
            LerpedFromPlayerFalling = true;
        }
        else
        {
            endDampAmount = normalPanAmount;
            LerpedFromPlayerFalling = false;
        }

        float elapsedTime = 0f;
        while (elapsedTime < falldampTime)
        {
            elapsedTime += Time.deltaTime;

            // Fixed variable
            float currentDamp = Mathf.Lerp(startDampAmount, endDampAmount, elapsedTime / falldampTime);

            // Assigning back into the Cinemachine Damping Vector3 structure correctly
            Composer.Damping = new Vector3(Composer.Damping.x, currentDamp, Composer.Damping.z);

            yield return null;
        }

        IsLerpingYDamping = false;
    }

    #endregion
}