using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DemoEndingManager : MonoBehaviour
{
    [Header("Sequence Triggers")]
    public SubmarineController playerSubmarine;
    public Light subEmergencyLight;
    public Light[] interiorLights;
    public GameObject radarUI;
    public GameObject monsterModel;
    public Transform jumpScarePoint;

    [Header("UI & Effects")]
    public Image blackScreen;
    public GameObject endDemoText;
    public TextMeshProUGUI rebootPromptText;

    [Header("Audio")]
    public AudioSource distantRoarSound;
    public AudioSource earthquakeSound;
    public AudioSource systemOfflineSound; // เสียง Error
    public AudioSource systemRebootSound;
    public AudioSource jumpScareSound;

    [Header("Player Breathing Sounds")]
    public AudioSource breathingPanicSound;
    public AudioSource breathingPostRebootSound;

    [Header("Pacing Settings")]
    [Tooltip("เวลารอหลังจากระบบออนไลน์แล้ว ก่อนที่ผีจะพุ่งชน (8 วินาทีตามที่ขอ)")]
    public float finalJumpScareDelay = 8.0f;

    private bool sequenceStarted = false;
    private bool needsReboot = false;
    private bool isFlickering = false;
    private bool isBlinking = false;

    private Coroutine blinkCoroutine;

    void Start()
    {
        if (rebootPromptText) rebootPromptText.gameObject.SetActive(false);
        if (endDemoText) endDemoText.SetActive(false);
        if (monsterModel) monsterModel.SetActive(false);

        if (blackScreen)
        {
            blackScreen.gameObject.SetActive(true);
            blackScreen.color = new Color(0, 0, 0, 0);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !sequenceStarted)
        {
            StartCoroutine(PlayDemoEndingSequence());
        }
    }

    void Update()
    {
        if (needsReboot && Input.GetKeyDown(KeyCode.R))
        {
            StartCoroutine(RebootSystemRoutine());
        }
    }

    float GetAudioLength(AudioSource source)
    {
        if (source != null && source.clip != null) return source.clip.length;
        return 2.0f;
    }

    IEnumerator PlayDemoEndingSequence()
    {
        sequenceStarted = true;

        if (distantRoarSound) distantRoarSound.Play();
        yield return new WaitForSeconds(GetAudioLength(distantRoarSound) + 0.5f);

        // 1. เริ่มแผ่นดินไหว + ไฟกระพริบ + หายใจแพนิค + กระพริบตา
        if (earthquakeSound) earthquakeSound.Play();

        isFlickering = true;
        StartCoroutine(FlickerLightsRoutine());

        if (breathingPanicSound)
        {
            breathingPanicSound.loop = true;
            breathingPanicSound.Play();
        }

        isBlinking = true;
        blinkCoroutine = StartCoroutine(BlinkEyesRoutine());

        float quakeTime = GetAudioLength(earthquakeSound);
        StartCoroutine(SmoothCameraShake(quakeTime, 0.8f));

        yield return new WaitForSeconds(quakeTime);

        // 2. ไฟดับวูบ! + เสียง Error ร้องวนลูป (Loop)
        isFlickering = false;
        if (systemOfflineSound)
        {
            systemOfflineSound.loop = true; // ตั้งให้ลูป
            systemOfflineSound.Play();
        }

        subEmergencyLight.enabled = false;
        SetInteriorLights(false);
        radarUI.SetActive(false);
        playerSubmarine.hasPower = false;

        // 3. ขึ้นข้อความ [R] ทันทีกลางเสียง Error
        needsReboot = true;
        if (rebootPromptText)
        {
            rebootPromptText.gameObject.SetActive(true);
            rebootPromptText.text = "SYSTEM FAILURE.\nPRESS [R] TO REBOOT.";
        }
    }

    IEnumerator RebootSystemRoutine()
    {
        needsReboot = false;
        if (rebootPromptText) rebootPromptText.gameObject.SetActive(false);

        // 1. หยุดเสียง Error + หยุดกระพริบตา + ดับเสียงแพนิค
        if (systemOfflineSound) systemOfflineSound.Stop();
        isBlinking = false;
        if (blinkCoroutine != null) StopCoroutine(blinkCoroutine);
        if (blackScreen) blackScreen.color = new Color(0, 0, 0, 0f);
        if (breathingPanicSound) breathingPanicSound.Stop();

        // 2. เสียงสตาร์ทเครื่องยนต์ (รอจนเครื่องติดเสร็จ)
        if (systemRebootSound) systemRebootSound.Play();
        yield return new WaitForSeconds(GetAudioLength(systemRebootSound));

        // 3. เครื่องติด! ระบบออนไลน์
        subEmergencyLight.enabled = true;
        SetInteriorLights(true);
        radarUI.SetActive(true);
        playerSubmarine.hasPower = true;

        // === 4. เริ่มเสียงหายใจอันใหม่ตรงนี้ (จะได้นับเวลาเป๊ะๆ) ===
        if (breathingPostRebootSound)
        {
            breathingPostRebootSound.loop = false; // ปิดลูป เพราะเราจะเอาให้มันจบพอดีเป๊ะ
            breathingPostRebootSound.Play();
        }

        // 5. โผล่จุดแดงบนเรดาร์!
        monsterModel.transform.position = jumpScarePoint.position;
        monsterModel.SetActive(true);

        // === 6. คำนวณเวลาให้ผี "พุ่งชนกระจก" ในวินาทีที่เสียงหายใจหยุดพอดี ===
        float breathTime = GetAudioLength(breathingPostRebootSound);
        float crashTime = 1.5f; // เวลาที่ผีค่อยๆ แหวกหมอกเข้ามา

        // เวลารอ = ความยาวเสียงหายใจ(7 วิ) - เวลาพุ่ง(1.5 วิ) = รอ 5.5 วิ แล้วพุ่ง!
        float waitBeforeRush = Mathf.Max(0, breathTime - crashTime);
        yield return new WaitForSeconds(waitBeforeRush);

        // 7. เริ่มพุ่งชน!
        if (jumpScareSound) jumpScareSound.Play();
        StartCoroutine(SmoothCameraShake(crashTime, 0.5f));

        Vector3 startPos = jumpScarePoint.position;
        Vector3 targetCrashPos = playerSubmarine.transform.position + playerSubmarine.transform.forward * 1.5f;

        float t = 0;
        while (t < crashTime)
        {
            t += Time.deltaTime;
            monsterModel.transform.position = Vector3.Lerp(startPos, targetCrashPos, t / crashTime);
            yield return null;
        }

        // 8. กระแทกกระจก! (จุดนี้เสียงหายใจจะจบลงพอดีเป๊ะ ตัดเข้าจังหวะ Impact!)
        monsterModel.transform.position = targetCrashPos;
        StartCoroutine(SmoothCameraShake(0.5f, 2.0f));

        // ค้างหน้าจอไว้ 1 วิ ให้ช็อก
        yield return new WaitForSeconds(1.0f);

        // 9. ตัดจบเดโม
        if (blackScreen) blackScreen.color = new Color(0, 0, 0, 1);
        if (endDemoText) endDemoText.SetActive(true);

        // 10. รอ 8 วินาทีที่หน้าจอ TFW แล้วเตะออกจากเกม
        yield return new WaitForSeconds(8.0f);
        Debug.Log("เตะผู้เล่นออกจากเกมแล้ว!");
        Application.Quit();
    }

    // ฟังก์ชันเสริมอื่นๆ (Flicker, Shake, Blink) ยังคงเดิม
    IEnumerator FlickerLightsRoutine() { /* ...เดิม... */ while (isFlickering) { bool r = Random.value > 0.5f; subEmergencyLight.enabled = r; SetInteriorLights(r); yield return new WaitForSeconds(Random.Range(0.05f, 0.2f)); } }
    void SetInteriorLights(bool s) { foreach (Light l in interiorLights) if (l != null) l.enabled = s; }
    IEnumerator SmoothCameraShake(float d, float s) { Camera m = Camera.main; Vector3 o = m.transform.localPosition; float e = 0; while (e < d) { float c = Mathf.Lerp(s, 0, e / d); m.transform.localPosition = o + new Vector3(Random.Range(-1f, 1f) * c, Random.Range(-1f, 1f) * c, 0); e += Time.deltaTime; yield return null; } m.transform.localPosition = o; }
    IEnumerator BlinkEyesRoutine() { while (isBlinking) { if (blackScreen) blackScreen.color = new Color(0, 0, 0, 0.9f); yield return new WaitForSeconds(Random.Range(0.1f, 0.3f)); if (blackScreen) blackScreen.color = new Color(0, 0, 0, 0f); yield return new WaitForSeconds(Random.Range(0.2f, 0.8f)); } }
}