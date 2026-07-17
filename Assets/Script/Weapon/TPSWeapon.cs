using RootMotion.FinalIK;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TPSWeapon : MonoBehaviour
{
    [Header("Weapon Settings")]
    public WeaponManager.WeaponType weaponType = WeaponManager.WeaponType.Auto;

    [SerializeField] private Recoil recoil;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private AudioSource weaponAudioSource;
    [SerializeField] private GameObject bulletPrefab;

    public float recoilMagnitude = 0.1f;
    public Transform muzzle;
    public bool isFiring;
    private float fireTimer;
    private Camera mainCam;

    [Header("Parameters")]
    public float spreadAngle;
    public float fireRate;
    public int bulletAmount;
    public float bulletDamage;
    public float bulletSpeed = 50f;
    private bool canFire;
    private bool isBurstFiring;
    private int bulletsCount;
    public Animator animator;
    public bool requiresPump = false;

    public bool IsReloading = false;
    public bool usesMagazine = true;
    public int magazineSize = 30;
    private int currentAmmo = 30;
    public float reloadDuration = 2.5f;
    private float reloadTimer = 0f;

    private WeaponManager.WeaponName currentWeapon = WeaponManager.WeaponName.PrimaryWeapon;
    private readonly Dictionary<WeaponManager.WeaponName, int> savedAmmo = new();

    public AudioResource weaponMagInAudio;

    // Public target for bullets
    public Transform target;

    private void Start()
    {
        mainCam = Camera.main;
        currentAmmo = magazineSize;
        canFire = true;

        if (muzzle == null)
        {
            Debug.LogError("Muzzle transform is not assigned!");
        }
    }

    void OnEnable()
    {
        mainCam = Camera.main;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        mainCam = Camera.main;
    }

    public void OnFire(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        switch (weaponType)
        {
            case WeaponManager.WeaponType.Single:
                if (canFire)
                {
                    Fire();
                }
                break;

            case WeaponManager.WeaponType.Auto:
                isFiring = true;
                break;

            case WeaponManager.WeaponType.Burst:
                if (canFire && !isBurstFiring)
                {
                    Fire();
                }
                break;
        }
    }

    public void OnFireCancel(InputAction.CallbackContext context)
    {
        isFiring = false;
    }

    private void Update()
    {
        HandleReload();

        if (IsReloading) return;

        HandleBurstFiring();
        HandleAutoFiring();
        HandleFireCooldown();
    }

    private void HandleReload()
    {
        if (IsReloading)
        {
            reloadTimer += Time.deltaTime;
            if (reloadTimer >= reloadDuration)
            {
                currentAmmo = magazineSize;
                IsReloading = false;
                reloadTimer = 0f;
                animator?.SetTrigger("ResetReloadToIdel");
            }
        }
    }

    private void HandleBurstFiring()
    {
        if (isBurstFiring)
        {
            fireTimer += Time.deltaTime;
            if (fireTimer >= fireRate)
            {
                fireTimer = 0f;
                FireSingleBullet();
                bulletsCount++;
                if (bulletsCount >= bulletAmount)
                {
                    isBurstFiring = false;
                    bulletsCount = 0;
                    canFire = false;
                    fireTimer = 0f;
                }
            }
        }
    }

    private void HandleAutoFiring()
    {
        if (isFiring && canFire)
        {
            fireTimer += Time.deltaTime;
            if (fireTimer >= fireRate)
            {
                Fire();
                fireTimer = 0f;
            }
        }
    }

    private void HandleFireCooldown()
    {
        if (!canFire && !isBurstFiring)
        {
            fireTimer += Time.deltaTime;
            if (fireTimer >= fireRate)
            {
                canFire = true;
                fireTimer = 0f;
            }
        }
    }

    public void Fire()
    {
        if (!canFire || isBurstFiring || IsReloading) return;
        if (!TryShoot()) return;

        switch (weaponType)
        {
            case WeaponManager.WeaponType.Single:
                for (int i = 0; i < bulletAmount; i++)
                {
                    FireSingleBullet();
                }
                canFire = false;
                fireTimer = 0f;
                break;

            case WeaponManager.WeaponType.Auto:
                FireSingleBullet();
                break;

            case WeaponManager.WeaponType.Burst:
                isBurstFiring = true;
                bulletsCount = 0;
                fireTimer = fireRate;
                break;
        }

        if (requiresPump)
        {
            animator?.SetTrigger("Pump");
        }
    }

    private void FireSingleBullet()
    {
        if (currentAmmo <= 0) return;

        // Get target position
        Vector3 targetPosition;
        Vector3 aimDirection;

        if (target != null)
        {
            // Use the public target transform
            targetPosition = target.position;
            aimDirection = (targetPosition - muzzle.position).normalized;
        }
        else
        {
            // Fallback to camera ray
            aimDirection = GetAimDirection();
            targetPosition = GetTargetPoint(aimDirection);
        }

        // Add spread if moving
        if (characterController != null && characterController.velocity.magnitude > 0f && spreadAngle > 0f)
        {
            Quaternion spreadRot = Quaternion.AngleAxis(Random.Range(-spreadAngle, spreadAngle), mainCam.transform.up)
                                 * Quaternion.AngleAxis(Random.Range(-spreadAngle, spreadAngle), mainCam.transform.right);
            aimDirection = spreadRot * aimDirection;
            targetPosition = muzzle.position + aimDirection * Vector3.Distance(muzzle.position, targetPosition);
        }

        // Spawn bullet at muzzle position
        if (bulletPrefab != null && muzzle != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, muzzle.position, Quaternion.identity);
            BulletMovement bulletMovement = bullet.GetComponent<BulletMovement>();

            if (bulletMovement != null)
            {
                // Calculate speed based on distance
                float distance = Vector3.Distance(muzzle.position, targetPosition);
                float actualSpeed = Mathf.Clamp(distance * 1.5f, 30f, bulletSpeed);

                bulletMovement.SetTrail(muzzle.position, targetPosition, actualSpeed);
            }
            else
            {
                // Fallback: simple movement without BulletMovement component
                Debug.LogWarning("BulletMovement component not found on bullet prefab!");
                Destroy(bullet, 2f);
            }

            // Raycast from muzzle to target for hit detection
            RaycastHit hit;
            if (Physics.Raycast(muzzle.position, aimDirection, out hit, Mathf.Infinity))
            {
                Debug.DrawLine(muzzle.position, hit.point, Color.red, 0.5f);

                // Apply damage to hit object
                IDamageable damageable = hit.collider.GetComponent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(bulletDamage);
                }
            }
        }

        // Apply recoil
        recoil?.Fire(recoilMagnitude);

        // Reduce ammo
        currentAmmo--;

        // Auto reload if empty
        if (currentAmmo <= 0 && usesMagazine && !IsReloading)
        {
            StartReload();
        }
    }

    private Vector3 GetAimDirection()
    {
        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam == null) return Vector3.forward;
        }

        Vector3 screenCenter = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
        Ray cameraRay = mainCam.ScreenPointToRay(screenCenter);
        return cameraRay.direction;
    }

    private Vector3 GetTargetPoint(Vector3 aimDirection)
    {
        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam == null) return Vector3.zero;
        }

        Ray cameraRay = new Ray(mainCam.transform.position, aimDirection);
        RaycastHit hit;

        if (Physics.Raycast(cameraRay, out hit, Mathf.Infinity))
        {
            return hit.point;
        }

        return cameraRay.origin + aimDirection * 999f;
    }

    public void OnReload(InputAction.CallbackContext context)
    {
        if (!context.performed) return;
        StartReload();
    }

    public void StartReload()
    {
        if (!usesMagazine || IsReloading || currentAmmo >= magazineSize) return;

        IsReloading = true;
        reloadTimer = 0f;
        animator?.SetTrigger("IsReload");
        PlayMagInAudio();
    }

    public void OnWeaponSwitch(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        int weaponNumber = (int)context.ReadValue<float>();
        SwitchWeapon(weaponNumber);
    }

    public void SwitchWeapon(int weaponNumber)
    {
        WeaponManager.WeaponName newWeapon = (WeaponManager.WeaponName)weaponNumber;

        // Save current ammo
        savedAmmo[currentWeapon] = currentAmmo;

        // Notify WeaponManager to switch
        WeaponManager weaponManager = GetComponent<WeaponManager>();
        if (weaponManager != null)
        {
            weaponManager.SwitchToWeapon(newWeapon);
        }
    }

    public int ApplyWeaponReloadSettings(WeaponManager.WeaponData data, WeaponManager.WeaponName weaponName)
    {
        savedAmmo[currentWeapon] = currentAmmo;

        usesMagazine = data.usesMagazine;
        magazineSize = data.magazineSize;
        reloadDuration = data.reloadTime;
        currentWeapon = weaponName;

        if (savedAmmo.TryGetValue(weaponName, out int saved))
            currentAmmo = saved;
        else
            currentAmmo = magazineSize;

        IsReloading = false;
        reloadTimer = 0f;
        return currentAmmo;
    }

    public bool TryShoot()
    {
        if (IsReloading) return false;

        if (usesMagazine && currentAmmo <= 0)
        {
            StartReload();
            return false;
        }

        return true;
    }

    private void PlayMagInAudio()
    {
        if (weaponAudioSource != null && weaponMagInAudio != null)
        {
            weaponAudioSource.resource = weaponMagInAudio;
            weaponAudioSource.Play();
        }
    }

    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => magazineSize;
}

public interface IDamageable
{
    void TakeDamage(float damage);
}