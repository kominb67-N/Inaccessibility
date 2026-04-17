using UnityEngine;
using UnityEngine.UI;

public class RadarBlip : MonoBehaviour
{
    public float fadeTime = 4.0f; // เวลาที่จุดจะค่อยๆ จางหาย (ควรใกล้เคียงกับ sonarCooldown)
    private Image blipImage;
    private Color startColor;

    void Start()
    {
        blipImage = GetComponent<Image>();
        startColor = blipImage.color;

        // ทำลายตัวเองเมื่อครบเวลา
        Destroy(gameObject, fadeTime);
    }

    void Update()
    {
        // ค่อยๆ ลดค่า Alpha (ความโปร่งใส) ลงเรื่อยๆ ทุกเฟรม
        if (blipImage != null)
        {
            startColor.a -= Time.deltaTime / fadeTime;
            blipImage.color = startColor;
        }
    }
}