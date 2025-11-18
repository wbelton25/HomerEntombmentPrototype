using UnityEngine;
public class CameraController : MonoBehaviour {
    public Transform player;
    public Transform thirdPersonOffset;
    public float mouseSensitivity=100f;
    public float aerialHeight=50f; // Height for aerial view
    public float aerialZoomSpeed=5f; // Scroll wheel zoom speed

    private bool isFirstPerson=true;
    private bool isAerialView=false;
    private float xRot=0f;
    private float currentAerialHeight;

    void Start(){
        Cursor.lockState=CursorLockMode.Locked;
        currentAerialHeight = aerialHeight;
    }

    void Update(){
        // V = Toggle first/third person
        if(Input.GetKeyDown(KeyCode.V)) {
            if (!isAerialView) {
                isFirstPerson=!isFirstPerson;
            }
        }

        // M = Toggle aerial (map) view
        if(Input.GetKeyDown(KeyCode.M)) {
            isAerialView=!isAerialView;
            if (isAerialView) {
                Debug.Log("Aerial view enabled. Use mouse wheel to zoom. Press M to return to normal view.");
            }
        }

        // Aerial view zoom with mouse wheel
        if (isAerialView) {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            currentAerialHeight -= scroll * aerialZoomSpeed;
            currentAerialHeight = Mathf.Clamp(currentAerialHeight, 10f, 100f);
        }

        // Update camera based on mode
        if(isAerialView) AerialView();
        else if(isFirstPerson) FirstPerson();
        else ThirdPerson();
    }

    void FirstPerson(){
        float mx=Input.GetAxis("Mouse X")*mouseSensitivity*Time.deltaTime;
        float my=Input.GetAxis("Mouse Y")*mouseSensitivity*Time.deltaTime;
        xRot-=my; xRot=Mathf.Clamp(xRot,-80f,80f);
        transform.localRotation=Quaternion.Euler(xRot,0,0);
        player.Rotate(Vector3.up*mx);
        transform.position=player.position+new Vector3(0,1.6f,0);
    }

    void ThirdPerson(){
        transform.position=thirdPersonOffset.position;
        transform.LookAt(player.position+Vector3.up*1.5f);
    }

    void AerialView(){
        // Position camera directly above player, looking down
        Vector3 aerialPos = player.position + new Vector3(0, currentAerialHeight, 0);
        transform.position = aerialPos;
        transform.rotation = Quaternion.Euler(90f, 0, 0); // Look straight down
    }
}
