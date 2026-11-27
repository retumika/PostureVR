using UnityEngine;
using TMPro;

public class PostureHUDMonitor : MonoBehaviour
{
    [Header("トラッキング対象")]
    [SerializeField] private Transform headAnchor;      // CenterEyeAnchor
    [SerializeField] private Transform leftHandAnchor;  // LeftHandAnchor
    [SerializeField] private Transform rightHandAnchor; // RightHandAnchor

    [Header("VR画面上の表示UI")]
    [SerializeField] private TextMeshProUGUI statusText; // Text (TMP) を指定

    [Header("警告の閾値")]
    [SerializeField] private float forwardWarningCm = 5.0f; // 前方ズレ警告 (cm)
    [SerializeField] private float heightWarningCm = 4.0f;  // 高さ沈み警告 (cm)
    [SerializeField] private float pitchWarningDeg = 15.0f; // 下向き角度警告 (度)

    private bool isCalibrated = false;
    private Vector3 baseHeadPos;
    private Vector3 baseHandsCenterPos;
    private Quaternion baseHorizontalRot;

    void Start()
    {
        if (statusText != null)
        {
            statusText.text = "Sit straight and press [A] to calibrate";
            statusText.color = Color.white;
        }
    }

    void Update()
    {
        // 右コントローラーのAボタン（またはSpaceキー）で初期位置を記録
        if (OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch) || Input.GetKeyDown(KeyCode.Space))
        {
            Calibrate();
        }

        if (!isCalibrated || headAnchor == null || statusText == null) return;

        UpdatePostureDisplay();
    }

    public void Calibrate()
    {
        baseHeadPos = headAnchor.position;
        baseHandsCenterPos = (leftHandAnchor.position + rightHandAnchor.position) * 0.5f;

        Vector3 flatForward = Vector3.ProjectOnPlane(headAnchor.forward, Vector3.up).normalized;
        baseHorizontalRot = flatForward.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(flatForward, Vector3.up)
            : Quaternion.identity;

        isCalibrated = true;
    }

    private void UpdatePostureDisplay()
    {
        // 1. 基準位置からのローカル差分を計算（メートル → センチメートルに変換）
        Vector3 worldDelta = headAnchor.position - baseHeadPos;
        Vector3 localDelta = Quaternion.Inverse(baseHorizontalRot) * worldDelta;

        float forwardCm = localDelta.z * 100f; // 前方へのズレ (cm)
        float heightCm = localDelta.y * 100f;  // 上下へのズレ (cm)
        float sideCm = localDelta.x * 100f;    // 左右へのズレ (cm)

        // 2. 頭のピッチ角（上下の傾き）
        float pitchDeg = headAnchor.eulerAngles.x;
        if (pitchDeg > 180f) pitchDeg -= 360f;

        // 3. 手の移動量（体ごと動いたかの参考値）
        Vector3 currentHands = (leftHandAnchor.position + rightHandAnchor.position) * 0.5f;
        float handsShiftCm = Vector3.Distance(
            new Vector3(currentHands.x, 0, currentHands.z),
            new Vector3(baseHandsCenterPos.x, 0, baseHandsCenterPos.z)
        ) * 100f;

        // 4. 状態判定と文字色の決定
        bool isForwardBad = forwardCm > forwardWarningCm;
        bool isSlouchBad = (heightCm < -heightWarningCm) && (pitchDeg > pitchWarningDeg);

        string stateLabel;
        if (isForwardBad && isSlouchBad)
        {
            stateLabel = "[ALERT] Forward Head + Slouch";
            statusText.color = Color.red;
        }
        else if (isForwardBad)
        {
            stateLabel = "[WARN] Head Too Forward";
            statusText.color = Color.yellow;
        }
        else if (isSlouchBad)
        {
            stateLabel = "[WARN] Slouching";
            statusText.color = Color.yellow;
        }
        else
        {
            stateLabel = "[OK] Good Posture";
            statusText.color = Color.green;
        }

        // 5. VR画面上のテキストを更新
        statusText.text =
            $"{stateLabel}\n" +
            $"------------------------\n" +
            $"Forward : {forwardCm:+0.0;-0.0;0.0} cm\n" +
            $"Height  : {heightCm:+0.0;-0.0;0.0} cm\n" +
            $"Side    : {sideCm:+0.0;-0.0;0.0} cm\n" +
            $"Pitch   : {pitchDeg:+0.0;-0.0;0.0} deg\n" +
            $"Hands   : {handsShiftCm:0.0} cm";
    }
}