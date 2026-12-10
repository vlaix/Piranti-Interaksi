using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class QuitOnEscape : MonoBehaviour
{
    [SerializeField] private InputActionReference quitAction;
    [SerializeField] private GameObject objekA;

    private void OnEnable()
    {
        if (quitAction == null) return;
        quitAction.action.Enable();
        quitAction.action.performed += OnQuitPerformed;
    }

    private void OnDisable()
    {
        if (quitAction == null) return;
        quitAction.action.performed -= OnQuitPerformed;
        quitAction.action.Disable();
    }

    private void OnQuitPerformed(InputAction.CallbackContext context)
    {
        if(objekA.activeSelf) {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
