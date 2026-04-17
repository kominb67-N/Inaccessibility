using System.Collections;
using UnityEngine;

public class SonarJumpScare : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform monsterModel;
    public Transform lookTarget;
    public Transform hidePoint;
    public AudioSource scareSound;

    [Header("Settings")]
    public float hideSpeed = 35f;

    private bool isPlayerInZone = false;
    private bool hasTriggeredScare = false;
    private int scannableLayer;

    void Start()
    {
        // 1. ซ่อนโมเดลมอนสเตอร์ไปเลยตั้งแต่เริ่มเกม (ล่องหน 100%)
        if (monsterModel != null)
        {
            monsterModel.gameObject.SetActive(false);

            // ตั้งค่า Layer เป็น Scannable เตรียมรอไว้เลย
            scannableLayer = LayerMask.NameToLayer("Scannable");
            monsterModel.gameObject.layer = scannableLayer;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !hasTriggeredScare)
        {
            isPlayerInZone = true;

            // 2. พอผู้เล่นขับเรือมาเหยียบโซน ค่อยเสกตัวประหลาดให้โผล่ขึ้นมา!
            if (monsterModel != null)
            {
                monsterModel.gameObject.SetActive(true);
                Debug.Log("Monster Spawned! เตรียมตัวตกใจได้เลย...");
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInZone = false;
        }
    }

    void Update()
    {
        if (isPlayerInZone && !hasTriggeredScare)
        {
            Vector3 viewPos = playerCamera.WorldToViewportPoint(lookTarget.position);

            if (viewPos.z > 0 && viewPos.x > 0.1f && viewPos.x < 0.9f && viewPos.y >= 0.0f && viewPos.y <= 1.0f)
            {
                RaycastHit hit;
                Vector3 directionToMonster = lookTarget.position - playerCamera.transform.position;

                int layerMask = ~LayerMask.GetMask("Ignore Raycast");

                if (Physics.Raycast(playerCamera.transform.position, directionToMonster, out hit, 100f, layerMask))
                {
                    if (hit.collider.CompareTag("Enemy"))
                    {
                        StartCoroutine(ExecuteScare());
                    }
                }
            }
        }
    }

    IEnumerator ExecuteScare()
    {
        hasTriggeredScare = true;

        if (scareSound != null) scareSound.Play();

        // 3. มอนสเตอร์พุ่งมุดหนีลงรู
        while (Vector3.Distance(monsterModel.position, hidePoint.position) > 0.1f)
        {
            monsterModel.position = Vector3.MoveTowards(monsterModel.position, hidePoint.position, hideSpeed * Time.deltaTime);
            yield return null;
        }

        // 4. ปิด Active ซ่อนโมเดลอีกครั้งเมื่อหนีเสร็จ ทิ้งไว้แค่ความว่างเปล่า!
        monsterModel.gameObject.SetActive(false);
    }
}