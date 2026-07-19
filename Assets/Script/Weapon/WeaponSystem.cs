using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using static RootMotion.FinalIK.IKSolverVR;

public class WeaponSystem : MonoBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private Foxhole foxholeAimSystem;
    public LayerMask enemyLayerMask; // Layer mask for enemies
    public Vector3 target; // Public target transform
    public Transform muzzle; // Muzzle position for bullet spawn
    public GameObject bulletPrefab; // Bullet prefab with trail renderer
    public float bulletSpeed = 50f;
    public float bulletLifeTime = 2f;

    [Header("Weapon 1 - Rifle")]
    public int rifleMaxAmmo = 30;
    public int rifleCurrentAmmo;
    public float rifleFireRate = 0.1f; // Time between shots
    public float rifleReloadTime = 2f;
    public float rifleDamage = 20f;
    public float rifleRange = 100f;

    [Header("Weapon 2 - Shotgun")]
    public int shotgunMaxAmmo = 8;
    public int shotgunCurrentAmmo;
    public float shotgunFireRate = 0.8f;
    public float shotgunReloadTime = 2.5f;
    public float shotgunDamage = 10f;
    public float shotgunRange = 30f;
    public int pelletCount = 8;
    public float spreadAngle = 15f;

    [Header("Visual Effects")]
    public ParticleSystem muzzleFlash;
    public Light muzzleLight;
    public float lightDuration = 0.05f;

    // Private variables
    private enum FireMode { Auto, Single, Burst }
    private FireMode currentFireMode = FireMode.Auto;
    private bool isReloading = false;
    private float nextFireTime = 0f;
    private int currentWeapon = 1; // 1 = Rifle, 2 = Shotgun
    private int burstCount = 0;
    private const int BURST_SIZE = 3;
    private bool isFiring = false;

    // Animation/Visual
    private Animator weaponAnimator;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioResource rifleShotSound;
    public AudioResource shotgunShotSound;
    public AudioResource rifleReloadSound;
    public AudioResource shotgunReloadSound;
    public AudioResource shotgunPumpSound;
    public AudioResource emptySound;
    [SerializeField] private string enemyTag = "Enemy"; // Tag to look for

    [Header("Debug")]
    [SerializeField] private bool debugMode = true; // Turn on/off debug logs
    void Start()
    {
        // Initialize ammo
        rifleCurrentAmmo = rifleMaxAmmo;
        shotgunCurrentAmmo = shotgunMaxAmmo;

        // Get components
        weaponAnimator = GetComponent<Animator>();

        // Start with rifle
        SelectWeapon(1);
    }

    void Update()
    {

        target = foxholeAimSystem.GetAimPosition();
        // Weapon switching with 1 and 2 keys
        if (Input.GetKeyDown(KeyCode.Alpha1) && !isReloading)
        {
            SelectWeapon(1);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) && !isReloading)
        {
            SelectWeapon(2);
        }

        // Fire mode switching with Q
        if (Input.GetKeyDown(KeyCode.Q) && currentWeapon == 1 && !isReloading)
        {
            SwitchFireMode();
        }

        // Reload with R
        if (Input.GetKeyDown(KeyCode.R) && !isReloading)
        {
            StartReload();
        }

        // Handle firing
        HandleFiring();

        // Auto reload when ammo is 0
        if (GetCurrentAmmo() == 0 && !isReloading)
        {
            StartReload();
        }

        // Update muzzle light
        if (muzzleLight != null && muzzleLight.enabled)
        {
            muzzleLight.enabled = false;
        }
    }

    void HandleFiring()
    {
        if (isReloading) return;

        bool canFire = false;

        if (currentWeapon == 1) // Rifle
        {
            switch (currentFireMode)
            {
                case FireMode.Auto:
                    if (Input.GetButton("Fire1") && Time.time >= nextFireTime)
                        canFire = true;
                    break;
                case FireMode.Single:
                    if (Input.GetButtonDown("Fire1") && Time.time >= nextFireTime)
                        canFire = true;
                    break;
                case FireMode.Burst:
                    if (Input.GetButtonDown("Fire1") && Time.time >= nextFireTime && burstCount == 0)
                    {
                        canFire = true;
                        burstCount = BURST_SIZE;
                    }
                    break;
            }
        }
        else // Shotgun
        {
            if (Input.GetButtonDown("Fire1") && Time.time >= nextFireTime)
                canFire = true;
        }

        if (canFire && GetCurrentAmmo() > 0)
        {
            Fire();
        }
        else if (canFire && GetCurrentAmmo() == 0)
        {
            PlayEmptySound();
        }
    }

    void Fire()
    {
        if (currentWeapon == 1) // Rifle
        {
            FireRifle();

            // Handle burst fire
            if (currentFireMode == FireMode.Burst)
            {
                burstCount--;
                if (burstCount > 0)
                {
                    Invoke("Fire", rifleFireRate);
                }
            }
        }
        else // Shotgun
        {
            FireShotgun();
            // Pump animation/sound after firing
            if (shotgunCurrentAmmo > 0)
            {
                PlayShotgunPump();
            }
        }

        // Reduce ammo
        int currentAmmo = GetCurrentAmmo();
        SetCurrentAmmo(currentAmmo - 1);

        // Update next fire time
        float fireRate = currentWeapon == 1 ? rifleFireRate : shotgunFireRate;
        nextFireTime = Time.time + fireRate;

        // Muzzle flash effects
        PlayMuzzleEffects();
    }

    void FireRifle()
    {
        // Play sound
        PlaySound(rifleShotSound);

        // Raycast to target
        if (muzzle != null)
        {
            // Calculate direction from muzzle to target position
            Vector3 shootDirection = (target - muzzle.position).normalized;

            // Optional: Keep on XZ plane for top-down (remove if you want 3D shooting)
            // shootDirection.y = 0;

            // Perform raycast from muzzle position with layer mask
            RaycastHit hit;
            if (Physics.Raycast(muzzle.position, shootDirection, out hit, rifleRange, enemyLayerMask))
            {
                // Draw the raycast in the Scene view
                Debug.DrawRay(muzzle.position, shootDirection * hit.distance, Color.green, 2f);

                // Draw a sphere at the hit point
                Debug.DrawRay(hit.point, Vector3.up * 0.5f, Color.red, 2f);

                // Log the hit information
                Debug.Log($"🎯 Raycast HIT: {hit.collider.name} at {hit.point} (Distance: {hit.distance})");

                AdvancedLaserHitDetector hitDetector = hit.collider.GetComponent<AdvancedLaserHitDetector>();

                if (hitDetector != null)
                {
                    Vector3 localHit = hit.transform.InverseTransformPoint(hit.point);
                    hitDetector.PlayHitAnimation(localHit, rifleDamage);
                    Debug.Log($"💥 Damage applied: {rifleDamage} to {hit.collider.name}");
                }

                // Spawn bullet trail to hit point
                SpawnBullet(muzzle.position, hit.point);
            }
            else
            {
                // Draw the full raycast line (no hit)
                Vector3 endPoint = muzzle.position + shootDirection * rifleRange;
                Debug.DrawRay(muzzle.position, shootDirection * rifleRange, Color.yellow, 2f);
                Debug.Log($"❌ Raycast MISSED - No hit detected");

                // No hit - spawn bullet in direction
                SpawnBullet(muzzle.position, endPoint);
            }
        }
    }
    void FireShotgun()
    {
        // Play sound
        PlaySound(shotgunShotSound);

        if (target != null && muzzle != null)
        {
            Vector3 direction = (target - muzzle.position).normalized;

            for (int i = 0; i < pelletCount; i++)
            {
                // Random spread
                Vector3 spreadDirection = direction + UnityEngine.Random.insideUnitSphere * spreadAngle * 0.01f; spreadDirection.Normalize();

                // Raycast for each pellet
                RaycastHit hit;
                if (Physics.Raycast(muzzle.position, spreadDirection, out hit, shotgunRange))
                {
                    if (debugMode)
                    {
                        Debug.Log($"Shotgun pellet {i} hit: {hit.collider.name}");
                    }

                    // Check if it's an enemy
                    if (hit.collider.CompareTag(enemyTag))
                    {
                        AdvancedLaserHitDetector hitDetector = hit.collider.GetComponent<AdvancedLaserHitDetector>();
                        Vector3 localHit = hit.transform.InverseTransformPoint(hit.point);

                        if (hitDetector != null)
                        {
                            hitDetector.PlayHitAnimation(localHit, shotgunDamage);
                            if (debugMode)
                            {
                                Debug.Log($"💥 Shotgun damage applied: {shotgunDamage}");
                            }
                        }
                    }

                    SpawnBullet(muzzle.position, hit.point);
                }
                else
                {
                    Vector3 endPoint = muzzle.position + spreadDirection * shotgunRange;
                    SpawnBullet(muzzle.position, endPoint);
                }
            }
        }
    }

    void SpawnBullet(Vector3 start, Vector3 end)
    {
        if (bulletPrefab != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, start, Quaternion.identity);
            BulletMovement trail = bullet.GetComponent<BulletMovement>();
            if (trail != null)
            {
                trail.SetTrail(start, end, bulletSpeed);
            }
            else
            {
                // Simple bullet movement
                Rigidbody rb = bullet.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 direction = (end - start).normalized;
                    rb.linearVelocity = direction * bulletSpeed;
                }
            }
            Destroy(bullet, bulletLifeTime);
        }
    }

    void SelectWeapon(int weaponNumber)
    {
        currentWeapon = weaponNumber;

        if (debugMode)
        {
            Debug.Log($"Switched to weapon: {weaponNumber}");
        }

        // Update UI or weapon visibility here
        // You can disable/enable weapon models
        if (weaponAnimator != null)
        {
            weaponAnimator.SetTrigger($"Weapon{weaponNumber}");
        }
    }

    void SwitchFireMode()
    {
        if (currentWeapon == 1)
        {
            switch (currentFireMode)
            {
                case FireMode.Auto:
                    currentFireMode = FireMode.Single;
                    break;
                case FireMode.Single:
                    currentFireMode = FireMode.Burst;
                    break;
                case FireMode.Burst:
                    currentFireMode = FireMode.Auto;
                    break;
            }

            if (debugMode)
            {
                Debug.Log($"Fire mode: {currentFireMode}");
            }
        }
    }

    void StartReload()
    {
        if (isReloading) return;

        int currentAmmo = GetCurrentAmmo();
        int maxAmmo = GetMaxAmmo();

        if (currentAmmo < maxAmmo)
        {
            isReloading = true;
            float reloadTime = currentWeapon == 1 ? rifleReloadTime : shotgunReloadTime;
            AudioResource reloadSound = currentWeapon == 1 ? rifleReloadSound : shotgunReloadSound;

            PlaySound(reloadSound);

            if (debugMode)
            {
                Debug.Log($"Reloading weapon {currentWeapon}...");
            }

            Invoke("CompleteReload", reloadTime);
        }
    }

    void CompleteReload()
    {
        int maxAmmo = GetMaxAmmo();
        SetCurrentAmmo(maxAmmo);
        isReloading = false;

        if (debugMode)
        {
            Debug.Log($"Reload complete! Ammo: {GetCurrentAmmo()}/{maxAmmo}");
        }
    }

    void PlayShotgunPump()
    {
        if (shotgunPumpSound != null)
        {
            PlaySound(shotgunPumpSound);
        }
        // Trigger pump animation
        if (weaponAnimator != null)
        {
            weaponAnimator.SetTrigger("Pump");
        }
    }

    void PlayMuzzleEffects()
    {
        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }

        if (muzzleLight != null)
        {
            muzzleLight.enabled = true;
            Invoke("DisableMuzzleLight", lightDuration);
        }
    }

    void DisableMuzzleLight()
    {
        if (muzzleLight != null)
        {
            muzzleLight.enabled = false;
        }
    }
    //*********************AUDIO**************************

    void PlaySound(AudioResource clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.resource = clip;
            audioSource.Play();
        }
    }

    void PlayEmptySound()
    {
        if (emptySound != null)
        {
            PlaySound(emptySound);
        }

        if (debugMode)
        {
            Debug.Log("Empty magazine!");
        }
    }

    // Helper methods for current weapon
    int GetCurrentAmmo()
    {
        return currentWeapon == 1 ? rifleCurrentAmmo : shotgunCurrentAmmo;
    }

    void SetCurrentAmmo(int amount)
    {
        if (currentWeapon == 1)
            rifleCurrentAmmo = Mathf.Clamp(amount, 0, rifleMaxAmmo);
        else
            shotgunCurrentAmmo = Mathf.Clamp(amount, 0, shotgunMaxAmmo);
    }

    int GetMaxAmmo()
    {
        return currentWeapon == 1 ? rifleMaxAmmo : shotgunMaxAmmo;
    }

    public int GetCurrentWeapon()
    {
        return currentWeapon;
    }

    public string GetFireMode()
    {
        return currentFireMode.ToString();
    }
}