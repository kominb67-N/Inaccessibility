using System.Collections;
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
    public LayerMask scannableLayers;

    [Header("Scan Quality")]
    [Range(10, 720)]
    public int scanRays = 360;

    [Header("Blip Colors")]
    public Color environmentColor = Color.green;
    public Color supplyColor = Color.cyan;
    public Color enemyColor = Color.red;

    // === เพิ่มช่องใส่เสียงเตือนภัยตรงนี้ ===
    [Header("Audio Alerts")]
    public AudioSource enemyWarningSound; // เสียงตี๊ดๆ เวลากวาดเจอตัวประหลาด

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
        Vector3 relativePos = targetWorldPos - player.position;
        float angle = -player.eulerAngles.y;
        Vector3 rotatedPos = Quaternion.Euler(0, angle, 0) * relativePos;

        float uiRadius = radarRect.rect.width / 2f;
        float scale = uiRadius / radarMaxDistance;
        Vector2 uiPos = new Vector2(rotatedPos.x, rotatedPos.z) * scale;

        if (uiPos.magnitude <= uiRadius)
        {
            GameObject blip = Instantiate(blipPrefab, radarRect);
            RectTransform blipRect = blip.GetComponent<RectTransform>();
            blipRect.anchoredPosition = uiPos;
            blipRect.localScale = Vector3.one;

            Image blipImage = blip.GetComponent<Image>();
            if (blipImage != null)
            {
                blipImage.color = blipColor;
            }

            // === ถ้าระบบวาดจุดสีแดง (ศัตรู) ให้เล่นเสียงเตือนภัย! ===
            if (blipColor == enemyColor && enemyWarningSound != null)
            {
                // ป้องกันไม่ให้เสียงทับกันดังหนวกหู (ให้เล่นแค่ 1 ครั้งต่อการสแกน 1 รอบ)
                if (!enemyWarningSound.isPlaying)
                {
                    enemyWarningSound.Play();
                }
            }
        }
    }
}