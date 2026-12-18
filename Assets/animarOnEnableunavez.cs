using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class animarOnEnableunavez : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string stateName; // optional: set a specific state to play on enable

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        if (!animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController)
            return;

        // Rebind vuelve al estado inicial. Unity evaluará el primer cuadro una vez
        // activada la jerarquía completa, incluso si el Animator pertenece a un hijo.
        animator.Rebind();
        if (!string.IsNullOrEmpty(stateName))
            animator.Play(stateName, 0, 0f);
    }
}
