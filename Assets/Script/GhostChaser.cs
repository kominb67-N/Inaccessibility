using UnityEngine;
using TMPro;
using System.Collections;

public class GhostChaser : MonoBehaviour
{
    [Header("Targets")]
    public Transform playerSubmarine;
    public Camera playerCamera;
    public GameObject blackScreen;
    public TMP_Text endingText;
    public Animator ghostAnimator;

    [Header("Jumpscare Target")]
    public Transform jumpScarePoint;

    [Header("Settings")]
    public float chaseDistance = 40f;
    public float killDistance = 2.0f;
    public float crawlSpeed = 2f;
    public float maxShake = 0.1f;
    public string crawlParameterName = "IsCrawling";

    [Header("Audio (เสียงผี)")]
    public AudioSource crawlSound;
    public AudioSource screamSound;

    // 🟢 เก็บค่าเริ่มต้นของเสียง เพื่อเอาไว้คำนวณ
    private float maxCrawlVolume = 1f;

    private bool isChasing = false;
    public bool isDead = false; // 🟢 เปลี่ยนเป็น public เผื่อสคริปต์อื่นสั่งปิดการทำงาน
    private Vector3 originalCamPos;
    private bool hasScreamed = false;

    void Start()
    {
        if (playerCamera != null) originalCamPos = playerCamera.transform.localPosition;

        // 🟢 เก็บค่าความดังสูงสุดจากที่คุณตั้งไว้ใน Unity
        if (crawlSound != null) maxCrawlVolume = crawlSound.volume;
    }

    void Update()
    {
        if (playerSubmarine == null || isDead) return;

        if (Input.GetKeyDown(KeyCode.J))
        {
            StartCoroutine(DieSequence());
            return;
        }

        float distance = Vector3.Distance(transform.position, playerSubmarine.position);

        if (distance <= chaseDistance)
        {
            if (!isChasing)
            {
                isChasing = true;
                if (crawlSound != null)
                {
                    crawlSound.Play();
                    crawlSound.volume = 0f; // 🟢 เริ่มต้นให้เสียงเบาสุดก่อน
                }
            }

            Vector3 targetPosition = new Vector3(playerSubmarine.position.x, transform.position.y, playerSubmarine.position.z);
            transform.LookAt(targetPosition);
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, crawlSpeed * Time.deltaTime);

            if (ghostAnimator != null) ghostAnimator.SetBool(crawlParameterName, true);

            // 🟢 ระบบเสียงคลาน 3D อัจฉริยะ (ถ้าคุณไม่ได้ตั้งค่า 3D Sound ไว้ใน Unity)
            if (crawlSound != null && crawlSound.isPlaying)
            {
                // 1. ค่อยๆ เพิ่มความดังตามระยะทาง (ยิ่งใกล้ ยิ่งดัง)
                float volumePercent = 1f - (distance / chaseDistance);
                crawlSound.volume = maxCrawlVolume * volumePercent;

                // 2. ปรับความเร็วเสียง (Pitch) ให้ล้อกับความเร็วคลาน
                // สมมติความเร็วคลานปกติ (crawlSpeed = 2) จะได้ pitch = 1
                crawlSound.pitch = crawlSpeed / 2f;
            }
        }
        else
        {
            // ถ้าหลุดระยะไล่ล่า ให้หยุดเสียง
            if (isChasing && crawlSound != null) crawlSound.Stop();
            isChasing = false;
        }

        if (isChasing && playerCamera != null)
        {
            float currentShake = Mathf.Clamp(2f / distance, 0.01f, maxShake);
            float shakeX = Random.Range(-1f, 1f) * currentShake;
            float shakeY = Random.Range(-1f, 1f) * currentShake;
            playerCamera.transform.localPosition = new Vector3(originalCamPos.x + shakeX, originalCamPos.y + shakeY, originalCamPos.z);
        }

        if (isChasing && distance <= killDistance)
        {
            StartCoroutine(DieSequence());
        }
    }

    // 🟢 เพิ่มฟังก์ชันให้สคริปต์อื่นมาสั่งปิดผีได้!
    public void ForceStopGhost()
    {
        isDead = true;
        isChasing = false;
        if (crawlSound != null) crawlSound.Stop();
        if (ghostAnimator != null) ghostAnimator.SetBool(crawlParameterName, false);
        // สั่งปิด GameObject ตัวผีไปเลยก็ได้ เพื่อความชัวร์
        gameObject.SetActive(false);
    }

    IEnumerator DieSequence()
    {
        isDead = true;

        if (crawlSound != null) crawlSound.Stop();
        if (screamSound != null && !hasScreamed)
        {
            screamSound.Play();
            hasScreamed = true;
        }

        if (playerCamera != null)
        {
            playerCamera.transform.SetParent(null);
            playerCamera.clearFlags = CameraClearFlags.SolidColor;
            playerCamera.backgroundColor = Color.black;

            if (ghostAnimator != null) ghostAnimator.applyRootMotion = false;

            transform.SetParent(playerCamera.transform);

            if (jumpScarePoint != null)
            {
                Vector3 targetPos = jumpScarePoint.localPosition;
                Quaternion targetRot = jumpScarePoint.localRotation;

                Vector3 startPos = targetPos + new Vector3(0f, 0f, 2.0f);

                float lungeDuration = 0.15f;
                float elapsed = 0f;

                while (elapsed < lungeDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / lungeDuration;

                    transform.localPosition = Vector3.Lerp(startPos, targetPos, t);
                    transform.localRotation = targetRot;

                    yield return null;
                }

                elapsed = 0f;
                while (elapsed < 1.5f)
                {
                    elapsed += Time.deltaTime;
                    transform.localPosition = targetPos;
                    transform.localRotation = targetRot;
                    yield return null;
                }
            }
        }

        if (ghostAnimator != null) ghostAnimator.SetBool(crawlParameterName, false);
        transform.SetParent(null);

        if (blackScreen != null) blackScreen.SetActive(true);
        if (endingText != null)
        {
            endingText.gameObject.SetActive(true);
            endingText.text = "Scene 1/4: Bad ending";
            endingText.color = Color.red;
        }

        yield return new WaitForSeconds(3.5f);

        QuitGame();
    }

    void QuitGame()
    {
        Debug.Log("ออกจากเกม!");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}