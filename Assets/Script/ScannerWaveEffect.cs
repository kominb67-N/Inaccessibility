using UnityEngine;

public class ScannerWaveEffect : MonoBehaviour
{
    public float expandSpeed = 25.0f;
    public float lifeTime = 4.0f;

    [Header("Wave Start Settings")]
    public float startSize = 10.0f; // ขนาดเริ่มต้น (ปรับให้ใหญ่กว่าตัวยาน)

    void Start()
    {
        // บังคับให้คลื่นเกิดมามีขนาดใหญ่ทะลุกำแพงยานออกไปเลย
        transform.localScale = new Vector3(startSize, startSize, startSize);

        // สั่งทำลายลูกบอลนี้ทิ้งอัตโนมัติเมื่อครบเวลา
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        // ขยายขนาดลูกบอลขึ้นเรื่อยๆ ทุกเฟรม
        float growth = expandSpeed * Time.deltaTime;
        transform.localScale += new Vector3(growth, growth, growth);
    }
}