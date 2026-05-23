using UnityEngine;

public interface IWorldInteractable
{
    void Interact();
    string GetPromptText(KeyCode interactKey);
    Vector3 GetPromptWorldPosition();
}
