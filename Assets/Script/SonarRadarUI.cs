using System.Collections;
using System.Collections.Generic; // สำคัญ: ต้องใส่เพื่อใช้ List
using UnityEngine;
using UnityEngine.UI;

public class SonarRadarUI : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public GameObject blipPrefab;
    public RectTransform radarRect;

    [Header("Radar Settings")]
    public float radarMaxDistance = 80f;
    public float sonarExpandSpeed = 25f;
    public float blipFadeTime = 4.0f; // ระยะเวลาที่จุดจะค้างบนจอ
    public LayerMask scannableLayers;

    [Header("Scan Quality")]
    [Range(10, 720)]
    public int scanRays = 360;

    [Header("Blip Colors")]
    public Color environmentColor = Color.green;
    public Color supplyColor = Color.cyan;
    public Color enemyColor = Color.red;

    [Header("Audio Alerts")]
    public AudioSource enemyWarningSound;

    // === โครงสร้างข้อมูลสำหรับเก็บ "จุด" แต่ละจุดที่ถูกสร้างขึ้น ===
    private class ActiveBlip
    {
        public GameObject obj;
        public RectTransform rect;
        public Image image;
        public Vector3 worldPos;
        public float timer;
        public Color color;
    }

    // ลิสต์รายชื่อจุดทั้งหมดที่กำลังโชว์บนจอ
    private List<ActiveBlip> activeBlips = new List<ActiveBlip>();

    void Update()
    {
        // สั่งให้ตัวแม่อัปเดตตำแหน่งจุดทั้งหมดทุกๆ เฟรม!
        UpdateAllBlips();
    }

    public void PingRadar()
    {
        float angleStep = 360f / scanRays;

        for (int i = 0; i < scanRays; i++)
        {
            float currentAngle = i * angleStep;
            Vector3 direction = Quaternion.Euler(0, currentAngle, 0) * player.forward;

            RaycastHit hit;
            if (Physics.Raycast(player.position, direction, out hit, radarMaxDistance, scannableLayers))
            {
                Color blipColor = environmentColor;

                if (hit.collider.CompareTag("Supply"))
                {
                    blipColor = supplyColor;
                }
                else if (hit.collider.CompareTag("Enemy"))
                {
                    blipColor = enemyColor;
                }

                StartCoroutine(SpawnBlipDelayed(hit.point, blipColor));
            }
        }
    }

    IEnumerator SpawnBlipDelayed(Vector3 targetWorldPos, Color blipColor)
    {
        float distance = Vector3.Distance(player.position, targetWorldPos);
        float delay = distance / sonarExpandSpeed;

        yield return new WaitForSeconds(delay);

        CreateBlip(targetWorldPos, blipColor);
    }

    void CreateBlip(Vector3 targetWorldPos, Color blipColor)
    {
        // 1. สร้างจุดขึ้นมาบนหน้าจอ
        GameObject blip = Instantiate(blipPrefab, radarRect);
        RectTransform blipRect = blip.GetComponent<RectTransform>();
        blipRect.localScale = Vector3.one;

        Image blipImage = blip.GetComponent<Image>();
        if (blipImage != null)
        {
            blipImage.color = blipColor;
        }

        // 2. บันทึกข้อมูลจุดนี้ลงใน List เพื่อให้ตัวแม่ควบคุม
        ActiveBlip newBlip = new ActiveBlip();
        newBlip.obj = blip;
        newBlip.rect = blipRect;
        newBlip.image = blipImage;
        newBlip.worldPos = targetWorldPos; // จำพิกัดบนโลกไว้
        newBlip.timer = blipFadeTime;      // ตั้งเวลาตาย
        newBlip.color = blipColor;

        activeBlips.Add(newBlip); // ยัดใส่ List

        if (blipColor == enemyColor && enemyWarningSound != null)
        {
            if (!enemyWarningSound.isPlaying)
            {
                enemyWarningSound.Play();
            }
        }
    }

    // === หัวใจหลัก: ฟังก์ชันจัดระเบียบและเลื่อนจุด ===
    void UpdateAllBlips()
    {
        float uiRadius = radarRect.rect.width / 2f;
        float scale = uiRadius / radarMaxDistance;

        // วนลูปถอยหลัง (เพื่อป้องกันบั๊กเวลาลบข้อมูลทิ้งกลางคัน)
        for (int i = activeBlips.Count - 1; i >= 0; i--)
        {
            ActiveBlip b = activeBlips[i];
            b.timer -= Time.deltaTime;

            // ถ้าหมดเวลา หรือจุดถูกทำลายไปแล้ว ให้ลบออกจาก List
            if (b.timer <= 0 || b.obj == null)
            {
                if (b.obj != null) Destroy(b.obj);
                activeBlips.RemoveAt(i);
                continue;
            }

            // A. ทำเอฟเฟกต์จุดค่อยๆ จางหาย
            if (b.image != null)
            {
                Color c = b.color;
                c.a = b.timer / blipFadeTime;
                b.image.color = c;
            }

            // B. คำนวณตำแหน่งจุดบนจอให้ไหลตามการเคลื่อนที่ของยาน!
            Vector3 relativePos = b.worldPos - player.position;
            float angle = -player.eulerAngles.y;
            Vector3 rotatedPos = Quaternion.Euler(0, angle, 0) * relativePos;

            Vector2 uiPos = new Vector2(rotatedPos.x, rotatedPos.z) * scale;

            // ถ้าจุดหลุดขอบจอเรดาร์ไปแล้ว ให้ซ่อนไว้ชั่วคราว
            if (uiPos.magnitude > uiRadius)
            {
                b.obj.SetActive(false);
            }
            else
            {
                b.obj.SetActive(true);
                if (b.rect != null) b.rect.anchoredPosition = uiPos;
            }
        }
    }
}