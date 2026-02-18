using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using System;

public class Player : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed;
    public float gravity;
    public float accelerationTime;
    public float decelerationTime;

    [Header("Ground Check")]
    public Vector3 groundCheckPos;
    public LayerMask groundLayer;

    [Header("Jump Setting")]
    public float jumpForce;
    public float coyoteTime;
    public float jumpBufferTime;

    [Header("Attack")]
    public float attackCool;
    public float attackTime;
    public int chargeCount;
    public float minDragDist;

    Transform attackObj;
    float coyoteTimeCounter, jumpBufferTimeCounter;
    Rigidbody2D rb;
    Vector2 moveInput, dragStartWorld;
    bool jumpPressed, canMove = true, isJumping, isCutScene, isGround, isDragging, canAttack = true;
    int attackCount;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravity;

        attackObj = transform.GetChild(1);
    }

    void Update()
    {
        isGround = Physics2D.OverlapCircle(transform.position + groundCheckPos, 0.1f, groundLayer);

        if(isGround) coyoteTimeCounter = coyoteTime;
        else coyoteTimeCounter -= Time.deltaTime;

        if(jumpPressed) jumpBufferTimeCounter = jumpBufferTime;
        else jumpBufferTimeCounter -= Time.deltaTime;

        if(!isCutScene && !isJumping && canMove && jumpBufferTimeCounter > 0f && coyoteTimeCounter > 0f)
        {
            rb.linearVelocityY = jumpForce;
            jumpBufferTimeCounter = 0f;
            StartCoroutine(JumpCoolDown());
        }

        if(!canMove && isGround) canMove = true;

        jumpPressed = false;

        if(isCutScene) rb.gravityScale = 0;
        else rb.gravityScale = gravity;

        if(chargeCount <= attackCount)
            HandleRightClickDrag();
    }

    void HandleRightClickDrag()
    {
        var mouse = Mouse.current;
        if(mouse == null) return;

        // 우클릭 누름
        if(mouse.rightButton.wasPressedThisFrame)
        {
            isDragging = true;
            dragStartWorld = Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
        }

        // 우클릭 뗌
        if(mouse.rightButton.wasReleasedThisFrame && isDragging)
        {
            isDragging = false;
            Vector2 dragEndWorld = Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());

            float distance = Vector2.Distance(dragStartWorld, dragEndWorld);
            if(distance >= minDragDist)
            {
                Vector2 playerPos = transform.position;
                bool keepLeft = (dragEndWorld.x - dragStartWorld.x) * (playerPos.y - dragStartWorld.y)
                              - (dragEndWorld.y - dragStartWorld.y) * (playerPos.x - dragStartWorld.x)
                              < 0;

                EventBus.Slice(new SliceInfo(dragStartWorld, dragEndWorld, keepLeft));
            }
        }
    }

    public void OnMove(InputValue val)
    {
        moveInput = val.Get<Vector2>();
    }

    public void OnJump()
    {
        if(canMove) jumpPressed = true;
    }

    public void OnAttack()
    {
        if(isCutScene || !canAttack) return;

        attackObj.rotation = Quaternion.Euler(0, 0, GetAngleToMouse());

        StartCoroutine(AttackCoolDown());
    }

    float GetAngleToMouse()
    {
        Vector2 playerPos = transform.position;
        Vector2 mousePos  = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        Vector2 direction = mousePos - playerPos;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360f;

        return angle;
    }

    void FixedUpdate()
    {
        if(isCutScene || !canMove) moveInput = Vector2.zero;

        if(canMove)
        {
            float targetSpeed = moveInput.x * moveSpeed;
            float maxSpeedChange;

            if (Mathf.Abs(targetSpeed) > Mathf.Abs(rb.linearVelocityX))
                maxSpeedChange = moveSpeed / accelerationTime * Time.fixedDeltaTime;
            else
                maxSpeedChange = moveSpeed / decelerationTime * Time.fixedDeltaTime;

            rb.linearVelocityX = Mathf.MoveTowards(rb.linearVelocityX, targetSpeed, maxSpeedChange);
        }
    }

    public void SetCutScene(bool val)
    {
        isCutScene = val;
        if(val)
        {
            rb.linearVelocity = Vector2.zero;
            isJumping = false;
            rb.gravityScale = 0;
        }
        else
        {
            rb.gravityScale = gravity;
        }
    }

    IEnumerator JumpCoolDown()
    {
        isJumping = true;
        yield return new WaitForSeconds(0.2f);
        isJumping = false;
    }

    IEnumerator AttackCoolDown()
    {
        canAttack = false;

        attackObj.localScale = new Vector3(30, 0.3f, 1);
        attackObj.gameObject.SetActive(true);

        float time = 0;
        while(time <= attackTime)
        {
            attackObj.localScale = new Vector3(30, (1 - time / attackTime) * 0.3f, 1);
            time += Time.deltaTime;
            yield return null;
        }

        attackObj.gameObject.SetActive(false);

        yield return new WaitForSeconds(attackCool - attackTime);
        
        canAttack = true;
    }
}