using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraDimensionSwitcher : MonoBehaviour
{
    [Header("追従ターゲット（プレイヤーを指定）")]
    [SerializeField] private Transform playerTarget;
    [Tooltip("カメラが注視する高さの微調整（プレイヤーの足元が原点の場合は1.0くらい）")]
    [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1.0f, 0f);

    [Header("2D（真横）の設定：プレイヤーのローカル座標基準")]
    [SerializeField] private Vector3 offset2D = new Vector3(-10f, 1.5f, 0f);
    [SerializeField] private bool rotateWithPlayerIn2D = false;

    [Header("3D（三人称）の設定：プレイヤーのローカル座標基準")]
    [SerializeField] private Vector3 offset3D = new Vector3(0f, 3f, -5f);
    [SerializeField] private bool rotateWithPlayerIn3D = true;

    [Header("切り替えアニメーション設定")]
    [SerializeField] private float transitionDuration = 0.6f;
    [SerializeField] private AnimationCurve easeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("カメラ投影設定")]
    [SerializeField] private bool useOrthographicIn2D = true;
    [SerializeField] private float orthoSize2D = 5.0f;
    [SerializeField] private float fieldOfView3D = 60.0f;

    [Header("操作キー")]
    [SerializeField] private Key toggleKey = Key.Tab;

    private Camera targetCamera;
    private bool is3D = false;
    private float blendFactor = 0f; // 0 = 完全2D, 1 = 完全3D
    private Coroutine transitionCoroutine;

    void Awake()
    {
        targetCamera = GetComponent<Camera>();
        if (targetCamera == null) targetCamera = Camera.main;
    }

    void Start()
    {
        blendFactor = is3D ? 1f : 0f;
        ApplyProjection(is3D);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            ToggleDimension();
        }
    }

    void LateUpdate()
    {
        Vector3 targetCenter = (playerTarget != null ? playerTarget.position : Vector3.zero) + lookAtOffset;

        // 2D時のカメラ位置計算
        Vector3 worldOffset2D = (rotateWithPlayerIn2D && playerTarget != null)
            ? playerTarget.TransformDirection(offset2D)
            : offset2D;
        Vector3 pos2D = targetCenter + worldOffset2D;

        // 3D時のカメラ位置計算（プレイヤーの向きに合わせて背後に回り込む）
        Vector3 worldOffset3D = (rotateWithPlayerIn3D && playerTarget != null)
            ? playerTarget.TransformDirection(offset3D)
            : offset3D;
        Vector3 pos3D = targetCenter + worldOffset3D;

        // 位置を滑らかに補間
        transform.position = Vector3.Lerp(pos2D, pos3D, blendFactor);

        // 常にプレイヤーの中心（LookAtOffsetの位置）を向くように回転を自動計算
        Quaternion rot2D = Quaternion.LookRotation(targetCenter - pos2D);
        Quaternion rot3D = Quaternion.LookRotation(targetCenter - pos3D);
        transform.rotation = Quaternion.Slerp(rot2D, rot3D, blendFactor);
    }

    public void ToggleDimension()
    {
        if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
        transitionCoroutine = StartCoroutine(TransitionRoutine(!is3D));
    }

    private IEnumerator TransitionRoutine(bool to3D)
    {
        is3D = to3D;
        float startBlend = blendFactor;
        float endBlend = to3D ? 1f : 0f;

        if (to3D) ApplyProjection(true);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            blendFactor = Mathf.Lerp(startBlend, endBlend, easeCurve.Evaluate(t));
            yield return null;
        }

        blendFactor = endBlend;
        if (!to3D) ApplyProjection(false);
        transitionCoroutine = null;
    }

    private void ApplyProjection(bool to3D)
    {
        if (targetCamera != null && useOrthographicIn2D)
        {
            targetCamera.orthographic = !to3D;
            if (to3D) targetCamera.fieldOfView = fieldOfView3D;
            else targetCamera.orthographicSize = orthoSize2D;
        }
    }
}