using UnityEngine;
using UnityEngine.UI;

public class RadarBlip : MonoBehaviour
{
    public float fadeTime = 4.0f;
    private Image blipImage;
    private Color startColor;

    // === ตัวแปรสำหรับคำนวณตำแหน่งเรียลไทม์ ===
    private Vector3 worldPosition;
    private Transform playerTransform;
    private RectTransform radarRect;
    private float maxDistance;
    private bool isTracking = false;

    void Start()
    {
        blipImage = GetComponent<Image>();
        startColor = blipImage.color;
        Destroy(gameObject, fadeTime);
    }

    // ฟังก์ชันรับข้อมูลจากเรดาร์แม่
    public void Setup(Vector3 targetWorldPos, Transform player, RectTransform radar, float distance)
    {
        worldPosition = targetWorldPos;
        playerTransform = player;
        radarRect = radar;
        maxDistance = distance;
        isTracking = true;
    }

    void Update()
    {
        // 1. ลดความสว่าง (เฟดออก)
        if (blipImage != null)
        {
            startColor.a -= Time.deltaTime / fadeTime;
            blipImage.color = startColor;
        }

        // 2. ขยับจุดตามการเคลื่อนที่ของยาน
        if (isTracking && playerTransform != null && radarRect != null)
        {
            // ระยะห่างของจุดกับยานในโลกจริง
            Vector3 relativePos = worldPosition - playerTransform.position;

            // หมุนจุดสวนทางกับการหันของยาน
            float angle = -playerTransform.eulerAngles.y;
            Vector3 rotatedPos = Quaternion.Euler(0, angle, 0) * relativePos;

            // เทียบสเกลลงหน้าจอ UI
            float uiRadius = radarRect.rect.width / 2f;
            float scale = uiRadius / maxDistance;
            Vector2 uiPos = new Vector2(rotatedPos.x, rotatedPos.z) * scale;

            // ถ้าจุดหลุดขอบเรดาร์ไปแล้ว ให้ซ่อนไว้
            if (uiPos.magnitude > uiRadius)
            {
                blipImage.enabled = false;
            }
            else
            {
                blipImage.enabled = true;
                GetComponent<RectTransform>().anchoredPosition = uiPos;
            }
        }
    }
}