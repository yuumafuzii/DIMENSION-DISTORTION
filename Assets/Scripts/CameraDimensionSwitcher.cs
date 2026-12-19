
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraDimensionSwitcher : MonoBehaviour
{
    [Header("追従ターゲット")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1f, 0f);

    [Header("2D（平行投影）の設定")]
    [SerializeField] private Vector3 offset2D = new Vector3(-10f, 1.5f, 0f);
    [SerializeField] private bool rotateWithPlayerIn2D = false;
    [SerializeField] private float orthoSize2D = 5f;

    [Header("3D（透視投影）の設定")]
    [SerializeField] private Vector3 offset3D = new Vector3(0f, 3f, -5f);
    [SerializeField] private bool rotateWithPlayerIn3D = true;
    [SerializeField] private float fieldOfView3D = 60f;

    [Header("切り替え設定")]
    [SerializeField] private float transitionDuration = 1.5f;
    [SerializeField]
    private AnimationCurve easeCurve =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("操作キー")]
    [SerializeField] private Key toggleKey = Key.Tab;

    private Camera targetCamera;

    // false = 2D、true = 3D
    private bool is3D = false;

    // 0 = 完全平行投影、1 = 完全透視投影
    private float blendFactor = 0f;

    private Coroutine transitionCoroutine;

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
    }

    private void Start()
    {
        blendFactor = is3D ? 1f : 0f;
        UpdateProjection();
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            ToggleDimension();
        }
    }

    private void LateUpdate()
    {
        if (playerTarget == null) return;

        Vector3 targetCenter =
            playerTarget.position + lookAtOffset;

        // 2Dカメラ位置
        Vector3 worldOffset2D =
            rotateWithPlayerIn2D
            ? playerTarget.TransformDirection(offset2D)
            : offset2D;

        Vector3 pos2D = targetCenter + worldOffset2D;

        // 3Dカメラ位置
        Vector3 worldOffset3D =
            rotateWithPlayerIn3D
            ? playerTarget.TransformDirection(offset3D)
            : offset3D;

        Vector3 pos3D = targetCenter + worldOffset3D;

        // カメラ位置を補間
        transform.position =
            Vector3.Lerp(pos2D, pos3D, blendFactor);

        // カメラ回転を補間
        Quaternion rot2D =
            Quaternion.LookRotation(targetCenter - pos2D);

        Quaternion rot3D =
            Quaternion.LookRotation(targetCenter - pos3D);

        transform.rotation =
            Quaternion.Slerp(rot2D, rot3D, blendFactor);

        // 投影方式を更新
        UpdateProjection();
    }

    public void ToggleDimension()
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }

        is3D = !is3D;

        transitionCoroutine =
            StartCoroutine(TransitionRoutine(is3D));
    }

    private IEnumerator TransitionRoutine(bool to3D)
    {
        float startBlend = blendFactor;
        float endBlend = to3D ? 1f : 0f;

        float elapsed = 0f;

        float duration = Mathf.Max(transitionDuration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float curveValue = easeCurve.Evaluate(t);

            blendFactor = Mathf.Clamp01(
                Mathf.Lerp(startBlend, endBlend, curveValue)
            );

            yield return null;
        }

        blendFactor = endBlend;

        UpdateProjection();

        transitionCoroutine = null;
    }

    private void UpdateProjection()
    {
        if (targetCamera == null) return;

        // 完全2D
        if (blendFactor <= 0f)
        {
            targetCamera.orthographicSize = orthoSize2D;
            targetCamera.orthographic = true;
            targetCamera.ResetProjectionMatrix();
            return;
        }

        // 完全3D
        if (blendFactor >= 1f)
        {
            targetCamera.fieldOfView = fieldOfView3D;
            targetCamera.orthographic = false;
            targetCamera.ResetProjectionMatrix();
            return;
        }

        // 切り替え途中は独自の投影行列を使用
        float aspect = targetCamera.aspect;
        float near = targetCamera.nearClipPlane;
        float far = targetCamera.farClipPlane;

        Matrix4x4 orthoMatrix = Matrix4x4.Ortho(
            -orthoSize2D * aspect,
            orthoSize2D * aspect,
            -orthoSize2D,
            orthoSize2D,
            near,
            far
        );

        Matrix4x4 perspectiveMatrix = Matrix4x4.Perspective(
            fieldOfView3D,
            aspect,
            near,
            far
        );

        // 平行投影から透視投影へ徐々に補間
        Matrix4x4 resultMatrix = new Matrix4x4();

        for (int i = 0; i < 16; i++)
        {
            resultMatrix[i] = Mathf.Lerp(
                orthoMatrix[i],
                perspectiveMatrix[i],
                blendFactor
            );
        }

        // カスタム投影行列を適用
        targetCamera.orthographic = false;
        targetCamera.projectionMatrix = resultMatrix;
    }
}
