using UnityEngine;


public class RayTracer : MonoBehaviour
{

	private struct Sphere
	{
		public Transform transform;
		public Vector3 color;
		public float radius;
	};

	private struct ShaderSphere
	{
		public Vector3 position;
		public Vector3 color;
		public float radius;
	}

	#region Fields

	[SerializeField] private ComputeShader _spheresShader;
	[SerializeField] private RenderTexture _target;

	[Space(2)]
	[Header("Spheres")]
	[SerializeField] private GameObject _sphere;
	[SerializeField] private int _numOfSpheres = 2;
	[SerializeField] private Sphere[] _spheres;
	[SerializeField] private ShaderSphere[] _shaderSpheres;
	[SerializeField] private float _specularity;
	private ComputeBuffer _spheresBuffer;

	[Space(2)]

	[Header("Shader")]
	[SerializeField] private int _textureWidth = 256;
	[SerializeField] private int _lightBounces = 4;
	[SerializeField] private int _groundLevel = 0;

	private Camera _cam;
	private Vector3 _direction;

	#endregion

	// Get Camera component
	private void Awake()
	{
		_cam = GetComponent<Camera>();
	}

	// Scene setup
	private void Start()
	{
		SetupScene();
	}

	private Sphere[] GenerateRandomSpheres()
	{
		_spheres = new Sphere[_numOfSpheres];
		_shaderSpheres = new ShaderSphere[_numOfSpheres];
		for (int i = 0; i < _numOfSpheres; ++i)
		{
			Vector3 position = new Vector3(Random.Range(-40.0f, 40.0f), Random.Range(-5.0f, 20.0f), Random.Range(-5.0f, 20.0f));
			GameObject sphere = Instantiate(_sphere, position, Quaternion.identity);
			Color color = Random.ColorHSV();
			_spheres[i].radius = Random.Range(.5f, 4f);
			_spheres[i].color = new Vector3(color.r, color.g, color.b);
			sphere.transform.localScale = Vector3.one * _spheres[i].radius * 2;
			_spheres[i].transform = sphere.transform;
			sphere.GetComponent<MeshRenderer>().material.color = color;
			_shaderSpheres[i].position = position;
			_shaderSpheres[i].color = _spheres[i].color;
			_shaderSpheres[i].radius = _spheres[i].radius;
		}

		_spheresBuffer = new ComputeBuffer(_numOfSpheres, sizeof(float) * 7);
		_spheresBuffer.SetData(_shaderSpheres);


		return _spheres;
	}

	private void UpdateSpheres()
	{
		for (int i = 0; i < _numOfSpheres; ++i)
		{
			_shaderSpheres[i].position = _spheres[i].transform.position;
			_shaderSpheres[i].radius = _spheres[i].transform.localScale.x / 2;
		}
		_spheresBuffer.SetData(_shaderSpheres);
		
	}

	// Generate spheres, create and fill a buffer
	private void SetupScene()
	{
		GenerateRandomSpheres();

	}
	
	private void SetShaderParams()
	{
		_spheresShader.SetMatrix("_CameraToWorld", _cam.cameraToWorldMatrix);
		_spheresShader.SetMatrix("_CameraInverseProjection", _cam.projectionMatrix.inverse);
		_spheresShader.SetInt("_BufferSize", _numOfSpheres);
		_spheresShader.SetBuffer(0, "_Spheres", _spheresBuffer);
		_spheresShader.SetInt("_GroundYPos", _groundLevel);
		_spheresShader.SetInt("_LightBounces", _lightBounces);
		_spheresShader.SetVector("_Specular", Vector3.one * _specularity);
		UpdateSpheres();
	}

	//Called every camera render
	private void OnRenderImage(RenderTexture src, RenderTexture dest){
		InitRenderTexture(); // Make sure that render texture is correct

		_spheresShader.SetTexture(0, "Result", _target);
		SetShaderParams();

		int threadGroupsX = Mathf.CeilToInt(_textureWidth / 8.0f);
		int threadGroupsY = Mathf.CeilToInt(_textureWidth / 8.0f);
		_spheresShader.Dispatch(0, threadGroupsX, threadGroupsY, 1);

		Graphics.Blit(_target, dest);
	}

	private void InitRenderTexture()
	{
		if (_target == null || _target.width != _textureWidth || _target.height != _textureWidth)
		{
			if (_target != null)
			{
				_target.Release();
			}

			_target = new RenderTexture(_textureWidth, _textureWidth, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
			_target.enableRandomWrite = true;
			_target.Create();
		}
	}

	// Camera movement
	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyUp(KeyCode.S)) _direction.z++;
		if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyUp(KeyCode.W)) _direction.z--;

		if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyUp(KeyCode.A)) _direction.x++;
		if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyUp(KeyCode.D)) _direction.x--;

		if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyUp(KeyCode.LeftShift)) _direction.y++;
		if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyUp(KeyCode.Space)) _direction.y--;

		Vector3 rotationDelta = new Vector3(-Input.mousePositionDelta.y, Input.mousePositionDelta.x, 0) * Time.deltaTime * 40;
		transform.localEulerAngles = transform.rotation.eulerAngles + rotationDelta;

		Vector3 positionDelta = _direction * Time.deltaTime * 10;
		transform.position += positionDelta.x * transform.right + positionDelta.y * transform.up + positionDelta.z * transform.forward;
	}

	// Release all buffers
	private void OnDisable()
	{
		_spheresBuffer.Release();
		_target.Release();
	}
}
