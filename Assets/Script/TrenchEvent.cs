using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using System.Collections;

public class TrenchEvent : MonoBehaviour
{
    [Header("Cinematic Targets")]
    public SubmarineController subController;
    public Transform radioTransform;
    public Camera cutsceneCamera;
    public Transform[] cutscenePoints;

    [Header("Audio Sources")]
    public AudioSource radioStaticSound;
    public AudioSource tinnitusSound;
    public AudioSource prayerSound;
    public AudioSource pantingSound;

    [Header("Visual Effects")]
    public Image glitchOverlay;
    public Image blackScreen;
    public Volume blurVolume;

    private bool hasTriggered = false;

    void OnTriggerEnter(Collider other)
    {
        if (!hasTriggered && other.GetComponentInParent<SubmarineController>() != null)
        {
            hasTriggered = true;
            StartCoroutine(FinalHorrorSequence());
        }
    }

    IEnumerator FinalHorrorSequence()
    {
        // 1. ตัดการควบคุม
        if (subController.dialogSystem != null)
        {
            subController.dialogSystem.StopAllCoroutines();
            if (subController.dialogSystem.dialogBox != null) subController.dialogSystem.dialogBox.SetActive(false);
        }
        subController.enabled = false;

        // --- วินาทีที่ 0-4: วิทยุซ่า + หันมองวิทยุ (ภาพยังชัด) ---
        if (radioStaticSound != null) radioStaticSound.Play();

        float t1 = 0;
        Quaternion startRot = subController.cameraTransform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(radioTransform.position - subController.cameraTransform.position);

        while (t1 < 4.0f)
        {
            t1 += Time.deltaTime;
            subController.cameraTransform.rotation = Quaternion.Slerp(startRot, targetRot, t1 / 2.0f);
            if (blurVolume != null) blurVolume.weight = 0; // ยังไม่เบลอ
            yield return null;
        }
        subController.cameraTransform.rotation = targetRot;

        // --- วินาทีที่ 4-8: เสียงวิ้งเริ่ม + ค่อยๆ เบลอ (Blur 0 -> 1) ---
        if (tinnitusSound != null) tinnitusSound.Play();

        float t2 = 0;
        while (t2 < 4.0f)
        {
            t2 += Time.deltaTime;
            if (blurVolume != null) blurVolume.weight = t2 / 4.0f; // ค่อยๆ เบลอตามเสียงวิ้ง
            yield return null;
        }

        // --- วินาทีที่ 8-11: เสียงสวดเริ่ม (ภาพเบลอค้างไว้) ---
        if (prayerSound != null) { prayerSound.volume = 0.5f; prayerSound.Play(); }
        if (blurVolume != null) blurVolume.weight = 1.0f;
        yield return new WaitForSeconds(3.0f);

        // --- วินาทีที่ 11: เข้าภาพหลอนปุ๊บ "ออกเบลอ" ทันที (Blur = 0) ---
        if (blurVolume != null) blurVolume.weight = 0;

        subController.playerCamera.enabled = false;
        if (cutsceneCamera != null) cutsceneCamera.enabled = true;

        float halluPreLead = 0;
        while (halluPreLead < 3.0f)
        {
            halluPreLead += 0.8f;
            yield return StartCoroutine(FlashCutscene());
        }

        // --- วินาทีที่ 14-22: เสียงหัวใจเริ่ม (8 วินาที) + ภาพหลอนต่อ ---
        if (pantingSound != null) pantingSound.Play();

        float heartBeatT = 0;
        while (heartBeatT < 8.0f)
        {
            heartBeatT += 0.8f;
            yield return StartCoroutine(FlashCutscene());
        }

        // --- วินาทีที่ 22: เสียงหัวใจจบ -> หลับตา (จอดำ) + เสียงสวด Fade ---
        if (cutsceneCamera != null) cutsceneCamera.enabled = false;
        subController.playerCamera.enabled = true;
        subController.cameraTransform.rotation = targetRot;

        if (blackScreen != null)
        {
            blackScreen.gameObject.SetActive(true);
            blackScreen.color = Color.black;
        }

        // 🟢 เริ่ม Fade เสียงสวด และ เสียงวิ้ง ไปพร้อมๆ กัน (ใช้เวลา 2.5 วินาที)
        StartCoroutine(FadeAudio(prayerSound, 2.5f));
        StartCoroutine(FadeAudio(tinnitusSound, 2.5f)); // <--- เพิ่มบรรทัดนี้เข้ามาครับ!

        yield return new WaitForSeconds(1.5f); // หลับตาค้างไว้

        // ค่อยๆ ลืมตา
        float openT = 0;
        while (openT < 1f)
        {
            openT += Time.deltaTime;
            blackScreen.color = new Color(0, 0, 0, 1 - openT);
            yield return null;
        }

        // กระพริบตาจบ
        blackScreen.color = Color.black;
        yield return new WaitForSeconds(0.1f);
        if (blackScreen != null) blackScreen.gameObject.SetActive(false);

        StopAllSounds();
        subController.enabled = true;
    }

    IEnumerator FlashCutscene()
    {
        if (cutscenePoints.Length > 0)
        {
            Transform pt = cutscenePoints[Random.Range(0, cutscenePoints.Length)];
            cutsceneCamera.transform.position = pt.position;
            cutsceneCamera.transform.rotation = pt.rotation;
            if (glitchOverlay != null)
            {
                glitchOverlay.gameObject.SetActive(true);
                yield return new WaitForSeconds(0.1f);
                glitchOverlay.gameObject.SetActive(false);
            }
            else yield return new WaitForSeconds(0.1f);
        }
        else yield return new WaitForSeconds(0.1f);

        yield return new WaitForSeconds(0.7f);
    }

    IEnumerator FadeAudio(AudioSource src, float duration)
    {
        if (src == null) yield break;
        float startVol = src.volume;
        for (float i = 0; i < duration; i += Time.deltaTime)
        {
            src.volume = Mathf.Lerp(startVol, 0, i / duration);
            yield return null;
        }
        src.Stop();
    }

    void StopAllSounds()
    {
        if (radioStaticSound != null) radioStaticSound.Stop();
        if (tinnitusSound != null) tinnitusSound.Stop();
        if (prayerSound != null) prayerSound.Stop();
        if (pantingSound != null) pantingSound.Stop();
        if (blurVolume != null) blurVolume.weight = 0;
    }
}