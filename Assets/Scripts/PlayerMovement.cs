using UnityEngine;
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour {
    public float speed=5f; public float gravity=-9.81f; public float jumpHeight=1f;
    CharacterController ctrl; Vector3 vel;
    void Start(){ ctrl=GetComponent<CharacterController>(); }
    void Update(){
        float x=Input.GetAxis("Horizontal"), z=Input.GetAxis("Vertical");
        Vector3 move=transform.right*x+transform.forward*z;
        ctrl.Move(move*speed*Time.deltaTime);
        if(ctrl.isGrounded&&vel.y<0) vel.y=-2f;
        if(Input.GetButtonDown("Jump")&&ctrl.isGrounded)
            vel.y=Mathf.Sqrt(jumpHeight*-2f*gravity);
        vel.y+=gravity*Time.deltaTime;
        ctrl.Move(vel*Time.deltaTime);
    }
}
