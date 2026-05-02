using UnityEngine;
using TMPro;
using System.Collections;

public class SubmarineStatus : MonoBehaviour
{
    [Header("Survival Stats")]
    public float maxOxygen = 600f;
    private float currentOxygen;

    public float maxHealth = 100f;
    private float currentHealth;

    [Header("Dashboard Screens (ลากจอเล็กมาใส่)")]
    public TMP_Text oxygenScreenText;
    public TMP_Text healthScreenText;

    [Header("Alarms & Effects")]
    public AudioSource lowOxygenAlarm;
    public AudioSource crashSound;

    [Header("Ending 1 UI (ฉากจบ Bad Ending)")]
    public GameObject blackScreen;
    public TMP_Text endingText;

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
                TriggerGameOver("OXYGEN DEPLETED");
            }
        }
    }

    // 2. ระบบเลือดลดเมื่อขับเรือชนหินหรือผนังถ้ำ
    void OnCollisionEnter(Collision collision)
    {
        if (isDead) return;

        // เช็คความแรงของการชน
        float crashForce = collision.relativeVelocity.magnitude;

        // ขับชนเบาๆ เลือดก็ลดแล้ว! (เกณฑ์ 0.5f)
        if (crashForce > 0.5f)
        {
            float damage = crashForce * 1.5f;
            currentHealth -= damage;

            if (crashSound != null) crashSound.Play();

            UpdateScreens();

            // เลือดหมด = ตาย
            if (currentHealth <= 0)
            {
                TriggerGameOver("HULL BREACHED");
            }
        }
    }

    // 3. อัปเดตตัวเลขไปแสดงบนจอหน้าปัดเรือ
    void UpdateScreens()
    {
        if (oxygenScreenText != null)
        {
            float oxyPercent = (currentOxygen / maxOxygen) * 100f;
            oxygenScreenText.text = "O2: " + oxyPercent.ToString("F1") + "%";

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

        StartCoroutine(ShowBadEnding(reason));
    }

    IEnumerator ShowBadEnding(string reason)
    {
        if (blackScreen != null) blackScreen.SetActive(true);

        if (endingText != null)
        {
            endingText.gameObject.SetActive(true);
            endingText.text = "Scene 1/4: Bad ending\n<size=50%>" + reason + "</size>";
            endingText.color = Color.red;
        }

        yield return new WaitForSeconds(4f);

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