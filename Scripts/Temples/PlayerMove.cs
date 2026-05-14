using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    public float speed = 3;
    private PlayerInput input;
    private CharacterController cc;
    
    private void Start()
    {
        input = GetComponent<PlayerInput>();
        cc = GetComponent<CharacterController>();
    }

    private void Update()
    {
        Vector2 dir = input.actions["Move"].ReadValue<Vector2>();
        float horizontal = dir.x;
        float vertical = dir.y;
        
        cc.SimpleMove(speed * new Vector3(horizontal, 0, vertical));
    }
}
