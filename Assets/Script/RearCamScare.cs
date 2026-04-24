using UnityEngine;
using System.Collections;

public class RearCamScare : MonoBehaviour
{
    [Header("Targets")]
    public SubmarineController subController;
    public GameObject ghostObject;       // ตัวผีที่จะให้โผล่มา
    public GhostChaser ghostChaser;      // สคริปต์วิ่งตามที่อยู่บนตัวผี

    [Header("Shake Settings")]
    public float shakeBuildUpTime = 4f;  // ใช้เวลาบิ้วให้สั่นแรงขึ้นกี่วิ
    public float maxShakeForce = 0.3f;   // สั่นแรงสุดแค่ไหน

    [Header("Audio")]
    public AudioSource earthquakeSound;  // เสียงเรือลั่น/แผ่นดินไหว
    public AudioSource jumpscareSound;   // เสียงตู้ม! ตอนผีเริ่มวิ่ง

    private bool hasTriggered = false;

    void OnTriggerEnter(Collider other)
    {
        // ถ้าเรือขับมาชน Trigger นี้
        if (!hasTriggered && other.GetComponentInParent<SubmarineController>() != null)
        {
            hasTriggered = true;
            StartCoroutine(EpicScareSequence());
        }
    }

    IEnumerator EpicScareSequence()
    {
        Debug.Log("💀 เริ่มบิ้วอารมณ์: เรือสั่น!");
        if (earthquakeSound != null) earthquakeSound.Play();

        // ดึงกล้องหลักมาเขย่า
        Transform camTransform = subController.cameraTransform;
        Vector3 originalCamPos = camTransform.localPosition;

        float elapsed = 0f;

        // 1. ช่วงบิ้วอารมณ์ (แผ่นดินไหวแรงขึ้นเรื่อยๆ)
        while (elapsed < shakeBuildUpTime)
        {
            elapsed += Time.deltaTime;

            // คำนวณความแรงของการสั่น (จาก 0 ค่อยๆ เพิ่มไปจนถึง maxShakeForce)
            float currentForce = Mathf.Lerp(0f, maxShakeForce, elapsed / shakeBuildUpTime);

            // สุ่มตำแหน่งเขย่ากล้อง
            float shakeX = Random.Range(-1f, 1f) * currentForce;
            float shakeY = Random.Range(-1f, 1f) * currentForce;

            camTransform.localPosition = new Vector3(originalCamPos.x + shakeX, originalCamPos.y + shakeY, originalCamPos.z);

            yield return null;
        }

        // คืนกล้องกลับจุดเดิม
        camTransform.localPosition = originalCamPos;

        // 2. ช่วงช็อก (ปล่อยผี!)
        Debug.Log("😱 ปล่อยผีลงจอมองหลัง!");
        if (jumpscareSound != null) jumpscareSound.Play();

        if (ghostObject != null)
        {
            ghostObject.SetActive(true); // เปิดตัวผีให้โผล่มา
        }

        if (ghostChaser != null)
        {
            ghostChaser.enabled = true;
            ghostChaser.chaseDistance = 1000f; // บังคับให้ผีเห็นเรือทันที ไม่ต้องรอเข้าใกล้
        }
    }
}