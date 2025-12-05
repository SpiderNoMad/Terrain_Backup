using UnityEngine;

public class SimplePlayerController : MonoBehaviour
{
    [SerializeField] Plane plane;

    Vector3 controlInput;

    void Start()
    {
        if (plane == null)
        {
            plane = GetComponent<Plane>();
        }
    }

    void Update()
    {
        if (plane == null) return;

        // Throttle: W/S or Arrow Up/Down
        float throttle = 0;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
        {
            throttle = 1f;
        }
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
        {
            throttle = -1f;
        }
        plane.SetThrottleInput(throttle);

        // Pitch: Mouse Y or Vertical axis
        float pitch = -Input.GetAxis("Mouse Y") * 2f; // Negative because pulling back = pitch up
        if (Mathf.Abs(pitch) < 0.1f)
        {
            // Fallback to arrow keys
            if (Input.GetKey(KeyCode.DownArrow)) pitch = 1f;
            if (Input.GetKey(KeyCode.UpArrow)) pitch = -1f;
        }

        // Yaw: Q/E keys
        float yaw = 0;
        if (Input.GetKey(KeyCode.E)) yaw = 1f;
        if (Input.GetKey(KeyCode.Q)) yaw = -1f;

        // Roll: Mouse X or Horizontal axis
        float roll = -Input.GetAxis("Mouse X") * 2f;
        if (Mathf.Abs(roll) < 0.1f)
        {
            // Fallback to A/D or arrow keys
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) roll = 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) roll = -1f;
        }

        controlInput = new Vector3(pitch, yaw, roll);
        plane.SetControlInput(controlInput);

        // Lock/unlock cursor with Escape
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // Auto-lock cursor when clicking
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}