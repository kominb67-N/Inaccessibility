using UnityEngine;

public class SonarWave : MonoBehaviour
{
    public float expandSpeed = 20f; // ความเร็วในการแผ่ขยายของคลื่น
    public float maxRadius = 40f;   // ระยะจำกัดของคลื่น

    void Start()
    {
        // เริ่มต้นให้คลื่นมีขนาดเล็กมาก
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        // ขยายขนาดคลื่นขึ้นเรื่อยๆ
        transform.localScale += Vector3.one * expandSpeed * Time.deltaTime;

        // ถ้าคลื่นขยายจนถึงระยะจำกัด (Unity Sphere ขนาด scale 1 = รัศมี 0.5 ดังนั้นต้องคูณ 2)
        if (transform.localScale.x > maxRadius * 2f)
        {
            Destroy(gameObject); // ทำลายคลื่นทิ้งเมื่อสุดระยะ
        }
    }

    // เมื่อขอบคลื่นไปชนกับวัตถุใดๆ
    void OnTriggerEnter(Collider other)
    {
        // เช็คว่าวัตถุนั้นมีสคริปต์ ScannableObject (ที่เราทำไว้รอบที่แล้ว) ไหม
        ScannableObject scannable = other.GetComponent<ScannableObject>();
        if (scannable != null)
        {
            scannable.Reveal(); // สั่งให้วัตถุนั้นสว่างขึ้นมา!
        }
    }
}