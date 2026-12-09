using Cinemachine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowPlayer : MonoBehaviour
{
    [SerializeField] CinemachineVirtualCamera cinCam;
    void Start()=>cinCam.Follow = GameManager.Instance.player.transform;
    void Update(){
        if(GameManager.Instance.players.Length==1)return;
        var c = GameManager.Instance.currentRoom.bounds.center;
        cinCam.Follow = null;
        cinCam.transform.position = new Vector3(c.x, c.y, cinCam.transform.position.z);
    }
}
