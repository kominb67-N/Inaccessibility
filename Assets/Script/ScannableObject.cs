using UnityEngine;
using System.Collections;

public class ScannableObject : MonoBehaviour
{
    public Material hiddenMaterial;   // ใส่ Mat_Hidden
    public Material revealedMaterial; // ใส่ Mat_Revealed
    public float revealDuration = 3.0f; // ระยะเวลาที่สว่างก่อนจะมืดกลับไป

    private MeshRenderer meshRenderer;

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.material = hiddenMaterial; // เริ่มเกมมาให้กลายเป็นสีดำกลืนไปกับความมืด
    }

    // ฟังก์ชันนี้จะถูกเรียกเมื่อยานส่ง Sonar มาโดน
    public void Reveal()
    {
        StopAllCoroutines(); // รีเซ็ตเวลาใหม่ถ้ากดสแกนรัวๆ
        StartCoroutine(RevealRoutine());
    }

    private IEnumerator RevealRoutine()
    {
        meshRenderer.material = revealedMaterial; // เปลี่ยนสีให้เรืองแสง
        yield return new WaitForSeconds(revealDuration); // รอเวลาตามที่ตั้งไว้
        meshRenderer.material = hiddenMaterial; // กลับไปมืดเหมือนเดิม
    }
}