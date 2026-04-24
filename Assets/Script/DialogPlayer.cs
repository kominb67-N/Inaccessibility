using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro; // ใช้ TextMeshPro

[System.Serializable]
public class DialogSlot
{
    public string slotName = "ท่อนพูดที่...";
    [TextArea(2, 5)]
    public string subtitleText;
    public AudioClip voiceClip;
}

public class DialogPlayer : MonoBehaviour
{
    [Header("UI References")]
    public GameObject dialogBox;
    public TMP_Text subtitleUI;
    public AudioSource audioSource;

    [Header("Typing Settings")]
    public float typingSpeed = 0.04f;

    [Header("Custom Voice Slots")]
    public List<DialogSlot> voiceSlots = new List<DialogSlot>();

    private Coroutine currentDialog;

    void Start()
    {
        if (subtitleUI != null) subtitleUI.text = "";
        if (dialogBox != null) dialogBox.SetActive(false);
    }

    public void PlaySlot(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < voiceSlots.Count)
        {
            if (currentDialog != null) StopCoroutine(currentDialog);
            currentDialog = StartCoroutine(TypeDialogRoutine(voiceSlots[slotIndex]));
        }
    }

    // === 🆕 ระบบเล่นเป็นคอมโบ (Sequence) ===
    public void PlaySequence(int[] sequenceIndices)
    {
        if (currentDialog != null) StopCoroutine(currentDialog);
        currentDialog = StartCoroutine(PlaySequenceRoutine(sequenceIndices));
    }

    IEnumerator PlaySequenceRoutine(int[] sequenceIndices)
    {
        foreach (int index in sequenceIndices)
        {
            if (index >= 0 && index < voiceSlots.Count)
            {
                // สั่งให้พิมพ์ประโยค และรอจนกว่าจะพูดจบ
                yield return StartCoroutine(TypeDialogRoutine(voiceSlots[index]));

                // พักหายใจ 0.5 วินาทีก่อนขึ้นประโยคถัดไป (ปรับให้เป็นธรรมชาติได้)
                yield return new WaitForSeconds(0.5f);
            }
        }
    }

    IEnumerator TypeDialogRoutine(DialogSlot slot)
    {
        if (dialogBox != null) dialogBox.SetActive(true);
        if (subtitleUI != null) subtitleUI.text = "";

        float audioDuration = 3.0f;
        if (slot.voiceClip != null && audioSource != null)
        {
            audioSource.clip = slot.voiceClip;
            audioSource.Play();
            audioDuration = slot.voiceClip.length;
        }

        float startTime = Time.time;
        string originalText = slot.subtitleText;
        string currentText = "";
        bool isAddingRichTextTag = false;

        for (int i = 0; i < originalText.Length; i++)
        {
            char c = originalText[i];
            if (c == '<') isAddingRichTextTag = true;
            currentText += c;

            if (isAddingRichTextTag)
            {
                if (c == '>') isAddingRichTextTag = false;
            }
            else
            {
                if (subtitleUI != null) subtitleUI.text = currentText;
                yield return new WaitForSeconds(typingSpeed);
            }
        }

        float timePassed = Time.time - startTime;
        if (timePassed < audioDuration)
        {
            yield return new WaitForSeconds(audioDuration - timePassed);
        }
        else
        {
            yield return new WaitForSeconds(2.0f);
        }

        if (subtitleUI != null) subtitleUI.text = "";
        if (dialogBox != null) dialogBox.SetActive(false);
    }
}