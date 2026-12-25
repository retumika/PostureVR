using UnityEngine;
using TMPro;

public class PostureHUDMonitor : MonoBehaviour{

    [Header("トラッキング対象")]

    [SerializeField] private Transform headAnchor;      // CenterEyeAnchor    [SerializeField] private Transform leftHandAnchor;  // LeftHandAnchor    [SerializeField] private Transform rightHandAnchor; // RightHandAnchor

    [Header("VR画面上の表示UI")]

    [SerializeField] private TextMeshProUGUI statusText; // Text (TMP) を指定

    [Header("警告の閾値")]

    [SerializeField] private float forwardWarningCm = 5.0f; // 前方ズレ警告 (cm)    [SerializeField] private float heightWarningCm = 4.0f;  // 高さ沈み警告 (cm)    [SerializeField] private float pitchWarningDeg = 15.0f; // 下向き角度警告 (度)

    [Header("自動開始")]

    [SerializeField] private float autoCalibrateDelay = 5.0f; // 起動から自動開始まで（秒）private bool isCalibrated = false;

    private Vector3 baseHeadPos;

    private Vector3 baseHandsCenterPos;

    private Quaternion baseHorizontalRot;


    private float elapsedTime = 0f;

    private bool autoCalibrated = false;


    void Start()

    {

        if (statusText != null)

        {

            statusText.text = "首をまっすぐにしてね\n5秒後に自動開始するよ";

            statusText.color = Color.white;

        }

    }


    void Update()

    {

        // 右コントローラーのAボタンでいつでも基準を記録し直せるif (OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch))

        {

            Calibrate();

            autoCalibrated = true; // 自動開始で上書きしない        }


        // 起動後5秒で自動キャリブレーションif (!isCalibrated && !autoCalibrated)

        {

            elapsedTime += Time.deltaTime;

            float remaining = Mathf.Max(0f, autoCalibrateDelay - elapsedTime);


            if (statusText != null)

            {

                statusText.text = $"まっすぐ座ってね\n{remaining:0.0} 秒後に自動開始";

                statusText.color = Color.white;

            }


            if (elapsedTime >= autoCalibrateDelay)

            {

                if (headAnchor == null || leftHandAnchor == null || rightHandAnchor == null)

                    return; // トラッキング対象が揃うまで待つCalibrate();

                autoCalibrated = true;

            }


            return;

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

        // 1. 基準位置からのローカル差分を計算（メートル → センチメートルに変換）Vector3 worldDelta = headAnchor.position - baseHeadPos;

        Vector3 localDelta = Quaternion.Inverse(baseHorizontalRot) * worldDelta;


        float forwardCm = localDelta.z * 100f; // 前方へのズレ (cm)float heightCm = localDelta.y * 100f;  // 上下へのズレ (cm)float sideCm = localDelta.x * 100f;    // 左右へのズレ (cm)// 2. 頭のピッチ角（上下の傾き）float pitchDeg = headAnchor.eulerAngles.x;

        if (pitchDeg > 180f) pitchDeg -= 360f;


        // 3. 手の移動量（体ごと動いたかの参考値）Vector3 currentHands = (leftHandAnchor.position + rightHandAnchor.position) * 0.5f;

        float handsShiftCm = Vector3.Distance(

            new Vector3(currentHands.x, 0, currentHands.z),

            new Vector3(baseHandsCenterPos.x, 0, baseHandsCenterPos.z)

        ) * 100f;


        // 4. 状態判定と文字色の決定bool isForwardBad = forwardCm > forwardWarningCm;

        bool isSlouchBad = (heightCm < -heightWarningCm) && (pitchDeg > pitchWarningDeg);


        string stateLabel;

        if (isForwardBad && isSlouchBad)

        {

            stateLabel = "<size= 110%>[警告]</size>\n ストレートネック＋猫背です";

            statusText.color = Color.red;

        }

        else if (isForwardBad)

        {

            stateLabel = "<size= 110%>[注意]</size>\n 頭が前に出ています";

            statusText.color = Color.yellow;

        }

        else if (isSlouchBad)

        {

            stateLabel = "<size= 110%>[注意]</size>\n ストレートネック気味です";

            statusText.color = Color.yellow;

        }

        else        {

            stateLabel = "<size= 110%>[良好]</size>\n 正しい姿勢です";

            statusText.color = Color.green;

        }


        // 5. VR画面上のテキストを更新        statusText.text =

            $"{stateLabel}\n" +

            $"------------------------\n" +

            $"前方ズレ : {forwardCm:+0.0;-0.0;0.0} cm\n" +

            $"高さ変化 : {heightCm:+0.0;-0.0;0.0} cm\n" +

            $"左右ズレ : {sideCm:+0.0;-0.0;0.0} cm\n" +

            $"上下角度 : {pitchDeg:+0.0;-0.0;0.0} 度\n" +

            $"手の移動 : {handsShiftCm:0.0} cm";

    }

}
