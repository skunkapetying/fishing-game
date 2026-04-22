using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

[RequireComponent(typeof(Collider2D))]
public class ScenePortal : MonoBehaviour
{
    public string destinationSceneName = "Town";
    public string destinationSpawnId = "Default";
    public string promptText = "Press E to Travel";

    private bool playerInside;
    private TextMeshPro promptLabel;

    void Awake()
    {
        Collider2D portalCollider = GetComponent<Collider2D>();
        portalCollider.isTrigger = true;
        CreatePromptLabel();
    }

    void Update()
    {
        if (!playerInside)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            SceneTransitionState.NextSpawnId = destinationSpawnId;
            SceneManager.LoadScene(destinationSceneName);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerMovement>() == null)
        {
            return;
        }

        playerInside = true;
        SetPromptVisible(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<PlayerMovement>() == null)
        {
            return;
        }

        playerInside = false;
        SetPromptVisible(false);
    }

    void CreatePromptLabel()
    {
        GameObject labelObject = new GameObject("PortalPrompt");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 1f, 0f);

        promptLabel = labelObject.AddComponent<TextMeshPro>();
        promptLabel.text = promptText;
        promptLabel.fontSize = 4f;
        promptLabel.alignment = TextAlignmentOptions.Center;
        promptLabel.color = Color.white;
        promptLabel.outlineWidth = 0.15f;
        promptLabel.outlineColor = Color.black;
        promptLabel.sortingOrder = 10;
        promptLabel.gameObject.SetActive(false);
    }

    void SetPromptVisible(bool isVisible)
    {
        if (promptLabel == null)
        {
            return;
        }

        promptLabel.text = promptText;
        promptLabel.gameObject.SetActive(isVisible);
    }
}
