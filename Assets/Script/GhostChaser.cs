using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement; // สำหรับทำ Time Loop ฉากจบ
using System.Collections;

public class GhostChaser : MonoBehaviour
{
    [Header("Targets")]
    public Transform playerSubmarine;
    public Camera playerCamera;
    public GameObject blackScreen;
    public Animator ghostAnimator; // 🟢 ลาก Animator ของผีมาใส่ที่นี่

    [Header("Settings")]
    public float chaseDistance = 50f;
    public float killDistance = 5f;
    public float maxShake = 0.5f;
    public string crawlParameterName = "IsCrawling"; // 🟢 ชื่อ Parameter ใน Animator

    private NavMeshAgent agent;
    private bool isChasing = false;
    private bool isDead = false;
    private Vector3 originalCamPos;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (playerCamera != null) originalCamPos = playerCamera.transform.localPosition;
    }

    void Update()
    {
        if (playerSubmarine == null || isDead) return;

        float distance = Vector3.Distance(transform.position, playerSubmarine.position);

        // 1. ถ้าเข้าใกล้ -> เริ่มวิ่งไล่ + สั่งเล่นอนิเมชันคลาน
        if (distance <= chaseDistance)
        {
            isChasing = true;
            agent.SetDestination(playerSubmarine.position);

            if (ghostAnimator != null)
                ghostAnimator.SetBool(crawlParameterName, true); // 🟢 สั่งเริ่มคลาน
        }

        // 2. ระบบเขย่ากล้องตามระยะทาง
        if (isChasing && playerCamera != null)
        {
            float currentShake = Mathf.Clamp(10f / distance, 0.05f, maxShake);
            float shakeX = Random.Range(-1f, 1f) * currentShake;
            float shakeY = Random.Range(-1f, 1f) * currentShake;
            playerCamera.transform.localPosition = new Vector3(originalCamPos.x + shakeX, originalCamPos.y + shakeY, originalCamPos.z);
        }

        // 3. โดนจับได้ -> ตายและเริ่มใหม่ (Time Loop)
        if (isChasing && distance <= killDistance)
        {
            StartCoroutine(DieSequence());
        }
    }

    IEnumerator DieSequence()
    {
        isDead = true;
        agent.isStopped = true;

        if (ghostAnimator != null)
            ghostAnimator.SetBool(crawlParameterName, false); // 🟢 หยุดคลาน

        if (playerCamera != null) playerCamera.transform.localPosition = originalCamPos;
        if (blackScreen != null) blackScreen.SetActive(true); // ใช้จอดำเฟด

        yield return new WaitForSeconds(2f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}