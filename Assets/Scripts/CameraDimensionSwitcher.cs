using System.Collections;
using UnityEngine;

public class CameraDimensionSwitcher : MonoBehaviour
{
    [Header("ターゲット設定（Transformを指定）")]
    [Tooltip("2D視点の時のカメラの位置・回転の基準")]
    [SerializeField] private Transform point2D;
    [Tooltip("3D視点の時のカメラの位置・回転の基準")]
    [SerializeField] private Transform point3D;

    [Header("直接数値で指定する場合（Transformが未設定の時に使用）")]
    [SerializeField] private Vector3 position2D = new Vector3(0, 0, -10);
    [SerializeField] private Vector3 rotation2D = new Vector3(0, 0, 0);
    [SerializeField] private Vector3 position3D = new Vector3(5, 5, -10);
    [SerializeField] private Vector3 rotation3D = new Vector3(20, -30, 0);

    [Header("切り替えアニメーション設定")]
    [Tooltip("切り替えにかかる時間（秒）")]
    [SerializeField] private float transitionDuration = 1.0f;
    [Tooltip("アニメーションの緩急カーブ")]
    [SerializeField] private AnimationCurve easeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("カメラ投影設定")]
    [Tooltip("2D時に平行投影(Orthographic)にするか")]
    [SerializeField] private bool useOrthographicIn2D = true;
    [SerializeField] private float orthoSize2D = 5.0f;
    [SerializeField] private float fieldOfView3D = 60.0f;

    [Header("操作キー")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

    private Camera targetCamera;
    private bool is3D = false;
    private Coroutine transitionCoroutine;

    // 外部スクリプトから現在の状態を取得・変更するためのプロパティ
    public bool Is3D => is3D;

    void Awake()
    {
        targetCamera = GetComponent<Camera>();
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    void Start()
    {
        // 初期状態を2Dとして即座に反映
        ApplyImmediate(false);
    }

    void Update()
    {
        // 設定したキーで切り替え（テスト用）
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleDimension();
        }
    }

    /// <summary>
    /// 2Dと3Dを交互に切り替える（外部からも呼び出し可能）
    /// </summary>
    public void ToggleDimension()
    {
        SwitchTo(!is3D);
    }

    /// <summary>
    /// 指定した次元へアニメーション付きで切り替える
    /// </summary>
    public void SwitchTo(bool to3D)
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        is3D = to3D;
        transitionCoroutine = StartCoroutine(TransitionRoutine(is3D));
    }

    /// <summary>
    /// 移動先や回転角度を外部スクリプトから動的に書き換えるメソッド
    /// </summary>
    public void SetCustomPoints(Vector3 pos2D, Vector3 rot2D, Vector3 pos3D, Vector3 rot3D)
    {
        point2D = null;
        point3D = null;
        position2D = pos2D;
        rotation2D = rot2D;
        position3D = pos3D;
        rotation3D = rot3D;
    }

    private IEnumerator TransitionRoutine(bool to3D)
    {
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        Vector3 endPos = GetTargetPosition(to3D);
        Quaternion endRot = Quaternion.Euler(GetTargetRotation(to3D));

        // 3Dへ移行する場合は、移動開始前に透視投影(Perspective)へ戻す
        if (to3D && useOrthographicIn2D && targetCamera != null)
        {
            targetCamera.orthographic = false;
            targetCamera.fieldOfView = fieldOfView3D;
        }

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float curveT = easeCurve.Evaluate(t);

            transform.position = Vector3.Lerp(startPos, endPos, curveT);
            transform.rotation = Quaternion.Slerp(startRot, endRot, curveT);

            yield return null;
        }

        transform.position = endPos;
        transform.rotation = endRot;

        // 2Dへの移行が完了したら平行投影(Orthographic)に切り替える
        if (!to3D && useOrthographicIn2D && targetCamera != null)
        {
            targetCamera.orthographic = true;
            targetCamera.orthographicSize = orthoSize2D;
        }

        transitionCoroutine = null;
    }

    private void ApplyImmediate(bool to3D)
    {
        is3D = to3D;
        transform.position = GetTargetPosition(to3D);
        transform.rotation = Quaternion.Euler(GetTargetRotation(to3D));

        if (targetCamera != null && useOrthographicIn2D)
        {
            targetCamera.orthographic = !to3D;
            if (to3D) targetCamera.fieldOfView = fieldOfView3D;
            else targetCamera.orthographicSize = orthoSize2D;
        }
    }

    private Vector3 GetTargetPosition(bool to3D)
    {
        if (to3D) return point3D != null ? point3D.position : position3D;
        return point2D != null ? point2D.position : position2D;
    }

    private Vector3 GetTargetRotation(bool to3D)
    {
        if (to3D) return point3D != null ? point3D.eulerAngles : rotation3D;
        return point2D != null ? point2D.eulerAngles : rotation2D;
    }
}
