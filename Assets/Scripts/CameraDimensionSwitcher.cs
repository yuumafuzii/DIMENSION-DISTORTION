
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraDimensionSwitcher : MonoBehaviour
{
    [Header("① プレイヤー設定")]

    [Tooltip("カメラが追従するプレイヤー")]
    [SerializeField] private Transform playerTarget;

    [Tooltip("プレイヤーの注視位置")]
    [SerializeField] private Vector3 lookAtOffset =
        new Vector3(0f, 1f, 0f);


    [Header("② 2Dカメラ設定")]

    [Tooltip("2D時のカメラ位置")]
    [SerializeField] private Vector3 offset2D =
        new Vector3(-10f, 1.5f, 0f);

    [Tooltip("プレイヤーの向きに合わせて位置を変更する")]
    [SerializeField] private bool rotateWithPlayerIn2D = false;

    [Tooltip("2D画面の表示範囲")]
    [SerializeField] private float orthoSize2D = 5f;


    [Header("③ 3Dカメラ設定")]

    [Tooltip("3D時のカメラ位置")]
    [SerializeField] private Vector3 offset3D =
        new Vector3(0f, 3f, -5f);

    [Tooltip("プレイヤーの向きに合わせて位置を変更する")]
    [SerializeField] private bool rotateWithPlayerIn3D = true;

    [Tooltip("3D画面の画角")]
    [SerializeField] private float fieldOfView3D = 60f;


    [Header("④ 次元切り替え設定")]

    [Tooltip("切り替えにかかる時間")]
    [SerializeField] private float transitionDuration = 1.5f;

    [Tooltip("切り替えの速度変化")]
    [SerializeField] private AnimationCurve easeCurve =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Tooltip("次元切り替えキー")]
    [SerializeField] private Key toggleKey = Key.Tab;


    [Header("⑤ カメラの円弧回転設定")]

    [Tooltip("プレイヤーの周囲を回る角度")]
    [SerializeField] private float rotationAngle = -90f;

    [Tooltip("回転軸。Y軸なら上下方向の軸を中心に回転")]
    [SerializeField] private Vector3 rotationAxis =
        Vector3.up;


    private Camera targetCamera;

    // false = 2D / true = 3D
    private bool is3D = false;

    // 0 = 2D / 1 = 3D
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

        // 2D時のカメラ位置
        Vector3 worldOffset2D =
            rotateWithPlayerIn2D
            ? playerTarget.TransformDirection(offset2D)
            : offset2D;

        // 3D時のカメラ位置
        Vector3 worldOffset3D =
            rotateWithPlayerIn3D
            ? playerTarget.TransformDirection(offset3D)
            : offset3D;

        // 回転軸
        Vector3 axis = rotationAxis.normalized;

        if (axis.sqrMagnitude < 0.001f)
        {
            axis = Vector3.up;
        }

        // 2D位置から円弧移動を開始
        Vector3 startOffset =
            Vector3.ProjectOnPlane(worldOffset2D, axis);

        // 回転する円の半径
        float startRadius = startOffset.magnitude;

        float endRadius =
            Vector3.ProjectOnPlane(worldOffset3D, axis).magnitude;

        // 円弧の回転角度
        Quaternion orbitRotation =
            Quaternion.AngleAxis(
                rotationAngle * blendFactor,
                axis
            );

        // 円弧上の方向を計算
        Vector3 orbitDirection =
            startRadius > 0.001f
            ? orbitRotation * (startOffset / startRadius)
            : Vector3.zero;

        // 半径を徐々に変化
        float currentRadius =
            Mathf.Lerp(startRadius, endRadius, blendFactor);

        // 回転軸方向の高さなども補間
        float startAxisPosition =
            Vector3.Dot(worldOffset2D, axis);

        float endAxisPosition =
            Vector3.Dot(worldOffset3D, axis);

        float currentAxisPosition =
            Mathf.Lerp(
                startAxisPosition,
                endAxisPosition,
                blendFactor
            );

        // 円弧上のカメラ位置
        Vector3 currentOffset =
            orbitDirection * currentRadius +
            axis * currentAxisPosition;

        // プレイヤーを中心にカメラを配置
        transform.position =
            targetCenter + currentOffset;

        // 常にプレイヤーを向く
        Vector3 lookDirection =
            targetCenter - transform.position;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation =
                Quaternion.LookRotation(lookDirection);
        }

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

        float duration =
            Mathf.Max(transitionDuration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(elapsed / duration);

            float curveValue =
                easeCurve.Evaluate(t);

            blendFactor = Mathf.Lerp(
                startBlend,
                endBlend,
                curveValue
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

        float aspect = targetCamera.aspect;
        float near = targetCamera.nearClipPlane;
        float far = targetCamera.farClipPlane;

        // 平行投影行列
        Matrix4x4 orthoMatrix =
            Matrix4x4.Ortho(
                -orthoSize2D * aspect,
                orthoSize2D * aspect,
                -orthoSize2D,
                orthoSize2D,
                near,
                far
            );

        // 透視投影行列
        Matrix4x4 perspectiveMatrix =
            Matrix4x4.Perspective(
                fieldOfView3D,
                aspect,
                near,
                far
            );

        // 投影行列を補間
        Matrix4x4 resultMatrix = new Matrix4x4();

        for (int i = 0; i < 16; i++)
        {
            resultMatrix[i] = Mathf.Lerp(
                orthoMatrix[i],
                perspectiveMatrix[i],
                blendFactor
            );
        }

        targetCamera.orthographic = false;
        targetCamera.projectionMatrix = resultMatrix;
    }
}
