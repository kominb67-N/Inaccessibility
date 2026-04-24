using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MonsterStalker : MonoBehaviour
{
    [Header("References")]
    public SubmarineController playerSubmarine;
    public Camera playerCamera;
    public Transform monsterModel;
    public Animator monsterAnimator;
    public AudioSource scareSound; // ใส่เสียงกรี๊ดหรือเสียงตุ้งแช่

    [Header("Wall Path")]
    public List<Transform> pathPoints = new List<Transform>();
    private int currentPointIndex = 0;

    [Header("Movement Settings")]
    public float creepSpeed = 0.15f;
    public float retreatSpeed = 2.5f;
    public float lookThreshold = 0.4f;  // จ้องแค่ไหนถึงจะเห็น
    public float jumpscareThreshold = 0.7f; // จ้องตรงๆ แค่ไหนถึงจะกรี๊ด (0.7 = จ้องเขม็ง)
    public float rotationSpeed = 5.0f;

    private bool isDead = false;
    private bool isRespawning = false;
    private bool isStaringSideBySide = false;

    void Start() => ResetMonster();

    void Update()
    {
        if (isDead || !playerSubmarine.isDriving || isRespawning) return; //
        if (pathPoints.Count == 0) return;

        // 1. คำนวณการมองเห็น
        Vector3 dir = (monsterModel.position - playerCamera.transform.position).normalized;
        float angle = Vector3.Dot(playerCamera.transform.forward, dir);

        bool isBeingWatched = angle > lookThreshold;
        bool isLookingDirectly = angle > jumpscareThreshold;

        // 2. ตรวจสอบว่าถึงจุด "จ้องข้างหู" หรือยัง
        // สมมติว่าจุดรองสุดท้าย (Count - 2) คือจุดที่มานั่งข้างๆ
        if (currentPointIndex >= pathPoints.Count - 2)
        {
            isStaringSideBySide = true;
        }

        if (isStaringSideBySide)
        {
            // === 👁️ โหมดจ้องหน้าวัดใจ ===
            // ผีจะหยุดคลาน และรอให้ผู้เล่นหันมามอง
            monsterModel.position = Vector3.MoveTowards(monsterModel.position, pathPoints[pathPoints.Count - 2].position, creepSpeed * Time.deltaTime);

            // ถ้าผู้เล่นหันไปสบตาตรงๆ... "ตู้ม!"
            if (isLookingDirectly)
            {
                TriggerJumpScare();
            }
        }
        else if (isBeingWatched)
        {
            // === 🏃 โหมดถอยหนี (เฉพาะตอนที่ยังมาไม่ถึงข้างหู) ===
            MoveAlongPath(false);
            if (monsterAnimator)
            {
                monsterAnimator.SetFloat("Speed", -1f);
                monsterAnimator.SetBool("isScared", true);
            }
            if (currentPointIndex == 0 && Vector3.Distance(monsterModel.position, pathPoints[0].position) < 0.1f)
                StartCoroutine(RespawnRoutine());
        }
        else
        {
            // === 👻 โหมดคลานตามผนังปกติ ===
            MoveAlongPath(true);
            if (monsterAnimator)
            {
                monsterAnimator.SetFloat("Speed", 1f);
                monsterAnimator.SetBool("isScared", false);
            }
        }
    }

    void MoveAlongPath(bool forward)
    {
        Transform target = pathPoints[currentPointIndex];
        monsterModel.position = Vector3.MoveTowards(monsterModel.position, target.position, (forward ? creepSpeed : retreatSpeed) * Time.deltaTime);
        Quaternion targetRot = Quaternion.LookRotation(target.forward, target.up);
        monsterModel.rotation = Quaternion.Slerp(monsterModel.rotation, targetRot, rotationSpeed * Time.deltaTime);

        if (Vector3.Distance(monsterModel.position, target.position) < 0.1f)
        {
            if (forward && currentPointIndex < pathPoints.Count - 1) currentPointIndex++;
            else if (!forward && currentPointIndex > 0) currentPointIndex--;
        }
    }

    void TriggerJumpScare()
    {
        isDead = true;
        playerSubmarine.hasPower = false; //

        // วาร์ปผีมาทับหน้าจอ (จุดสุดท้าย)
        monsterModel.position = pathPoints[pathPoints.Count - 1].position;
        monsterModel.rotation = pathPoints[pathPoints.Count - 1].rotation;

        if (monsterAnimator) monsterAnimator.SetTrigger("Attack");
        if (scareSound) scareSound.Play();

        Debug.Log("💀 จ้องหน้ากันทำไม! JUMPSCARE!");
    }

    IEnumerator RespawnRoutine()
    {
        isRespawning = true;
        monsterModel.gameObject.SetActive(false);
        yield return new WaitForSeconds(Random.Range(5f, 10f));
        ResetMonster();
        monsterModel.gameObject.SetActive(true);
        isRespawning = false;
    }

    void ResetMonster()
    {
        currentPointIndex = 0;
        isStaringSideBySide = false;
        monsterModel.position = pathPoints[0].position;
        monsterModel.rotation = pathPoints[0].rotation;
    }
}