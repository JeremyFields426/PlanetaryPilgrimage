using UnityEngine;
using UnityEngine.UI;

public class TriggerButtonWithKey : MonoBehaviour
{
    public KeyCode Key = KeyCode.None;

    void Update()
    {
        if (Input.GetKeyDown(Key) && TryGetComponent(out Button button))
        {
            button.onClick?.Invoke();
        }
    }
}