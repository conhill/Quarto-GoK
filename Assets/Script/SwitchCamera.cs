using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwitchCamera : MonoBehaviour
{
    // Start is called before the first frame update
    public GameObject Camera_1;
    public GameObject Camera_2;
    
    [Header("UI Elements")]
    [Tooltip("Canvas that should only be visible when on MainCamera (Camera_1)")]
    public GameObject moveCanvas;

    public int Manager;

    public void ChangeCamera(){
        GetComponent<Animator>().SetTrigger("Change");;
    }

    public void ManageCamera(){
        if(Manager == 0){
            Cam_2();
            Manager = 1;
        } else {
            Cam_1();
            Manager = 0;
        }
    }

    void Cam_1(){
        Camera_1.SetActive(true);
        Camera_2.SetActive(false);
        
        // Show MoveCanvas when on MainCamera
        if (moveCanvas != null)
        {
            moveCanvas.SetActive(true);
        }
    }

    void Cam_2(){
        Camera_1.SetActive(false);
        Camera_2.SetActive(true);
        
        // Hide MoveCanvas when on sideboard camera
        if (moveCanvas != null)
        {
            moveCanvas.SetActive(false);
        }
    }

}
