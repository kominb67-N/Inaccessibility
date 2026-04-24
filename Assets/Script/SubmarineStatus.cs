using UnityEngine;
using TMPro; // ใช้ TextMeshPro สำหรับจอเล็ก
using System.Collections;

public class SubmarineStatus : MonoBehaviour
{
    [Header("Survival Stats")]
    public float maxOxygen = 600f; // อ๊อกซิเจน 600 วินาที = 10 นาทีพอดีเป๊ะ!
    private float currentOxygen;

    public float maxHealth = 100f; // เลือดเรือ (ความทนทาน)
    private float currentHealth;

    [Header("Dashboard Screens (ลากจอเล็กมาใส่)")]
    public TMP_Text oxygenScreenText;
    public TMP_Text healthScreenText;

    [Header("Alarms & Effects")]
    public AudioSource lowOxygenAlarm;
    public AudioSource crashSound; // เสียงเหล็กกระแทกเวลาชน

    private bool isDead = false;

    void Start()
    {
        currentOxygen = maxOxygen;
        currentHealth = maxHealth;
        UpdateScreens();
    }

    void Update()
    {
        if (isDead) return;

        // 1. ลดอ๊อกซิเจนลงเรื่อยๆ ตามเวลาจริง
        if (currentOxygen > 0)
        {
            currentOxygen -= Time.deltaTime;
            UpdateScreens();

            // เตือนเมื่ออ๊อกซิเจนต่ำกว่า 20%
            if (currentOxygen <= (maxOxygen * 0.2f) && lowOxygenAlarm != null && !lowOxygenAlarm.isPlaying)
            {
                lowOxygenAlarm.Play();
            }

            // อ๊อกซิเจนหมด = ตาย
            if (currentOxygen <= 0)
            {
                TriggerGameOver("OXYGEN DEPLETED - ขาดอากาศหายใจ");
            }
        }
    }

    // 2. ระบบเลือดลดเมื่อขับเรือชนหินหรือผนังถ้ำ
    void OnCollisionEnter(Collision collision)
    {
        if (isDead) return;

        // เช็คความแรงของการชน (ชนเบาๆ ไม่เป็นไร ต้องชนแรงระดับนึง)
        float crashForce = collision.relativeVelocity.magnitude;
        if (crashForce > 2.0f)
        {
            // ยิ่งชนแรง เลือดยิ่งลดเยอะ
            float damage = crashForce * 1.5f;
            currentHealth -= damage;

            if (crashSound != null) crashSound.Play();

            UpdateScreens();

            // เลือดหมด = ตาย
            if (currentHealth <= 0)
            {
                TriggerGameOver("HULL BREACHED - เรือแตก");
            }
        }
    }

    // 3. อัปเดตตัวเลขไปแสดงบนจอหน้าปัดเรือ
    void UpdateScreens()
    {
        if (oxygenScreenText != null)
        {
            float oxyPercent = (currentOxygen / maxOxygen) * 100f;
            // โชว์ตัวเลขทศนิยม 1 ตำแหน่งให้ดูเหมือนหน้าปัดดิจิทัล
            oxygenScreenText.text = "O2: " + oxyPercent.ToString("F1") + "%";

            // ถ้าเหลือน้อย เปลี่ยนตัวหนังสือเป็นสีแดง
            oxygenScreenText.color = oxyPercent < 20f ? Color.red : Color.cyan;
        }

        if (healthScreenText != null)
        {
            healthScreenText.text = "HULL: " + Mathf.Ceil(currentHealth).ToString() + "%";
            healthScreenText.color = currentHealth < 30f ? Color.red : Color.green;
        }
    }

    // 4. เกิดอะไรขึ้นเมื่อตาย?
    void TriggerGameOver(string reason)
    {
        isDead = true;
        Debug.Log("💀 GAME OVER: " + reason);
        // ตรงนี้คุณสามารถสั่งให้จอดำ, เล่นคัตซีนเรือแตก, หรือโหลดฉาก Menu ใหม่ได้เลยครับ
    }
}