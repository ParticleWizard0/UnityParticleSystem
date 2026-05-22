using System.Runtime.InteropServices;
using UnityEngine;

//useful:
//https://thebookofshaders.com/
//https://catlikecoding.com/unity/tutorials/

//C# script create particles, uploads them and issues the draw call

//Compute shader update particle motion and lifetime every frame. Using compute Buffer is good in Unity as its a GPU buffer that can be used by compute and regular shaders and default compute buffers map to StructuredBuffer in HLSL.
//Each GPU thread updates one particle's values e.g. velocity every frame.

//Render shader reads the same particle buffer and turns each particle into a camera facing quad using SV_VertexID.This matches Graphics.DrawProceduralNow which draws geometry on the GPU without vertex or index buffers.
//Every frame render shader reads particle centres from the same buffer and expands each one into a quad. DrawProceduralNow allows drawing straight from buffer i.e. no mesh needed.

//This script creates intial particle data on CPU, uploads to GPU, runs compute shader each frame and draw particles procedurally with the rendering shader.
public class ParticleSystemGPU : MonoBehaviour
{

    [Tooltip("Position for system to appear")]
    [SerializeField] GameObject particleSpawn;

    [Header("Scriptable Objects")]
    [Tooltip("Where preset module goes")]
    [SerializeField] ParticleSystemPreset preset;

    //Stores all particle structs
    ComputeBuffer particleBuffer;
    int kernel;

    //Cache preset values
    ComputeShader computeShader => preset.computeShader;
    Material baseRenderMaterial => preset.renderMaterial;
    AppearanceModule Appearance => preset.appearanceModule;
    LifetimeModule Lifetime => preset.lifetimeModule;
    EmissionModule Emission => preset.emissionModule;
    DirectionModule Direction => preset.directionModule;
    ForcesModule Forces => preset.forcesModule;


    private Material runtimeMaterial;

    //Struct for each particle, has to match compute shader and render structs shader byte for byte (STRIDE)
    //https://docs.unity3d.com/6000.3/Documentation/ScriptReference/ComputeBufferType.Structured.html
    struct Particle
    {

        public Vector3 position; //12b
        public Vector3 velocity; //12b
        public float lifetime; //4b
        public float age; //4b
        public float size; //4b
        public Vector4 colour; //16b
        public float hasSpawned; //4b

        //Total stride = 56b

    }

    //Helper to swap blend modes
    void ApplyBlendMode()
    {
        //Guard
        if (Appearance == null || baseRenderMaterial == null) return;

        //Depending on blend mode selected in the appearance module:
        switch (Appearance.blendMode)
        {
            //Final = sourceColour * sourceAlpha + destinationColour * (1 - sourceAlpha)
            case ParticleBlendMode.Alpha:
                runtimeMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                runtimeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                break;
            //Final = sourceColour + destinationColour
            case ParticleBlendMode.Additive:
                runtimeMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                runtimeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                break;
            //Final = sourceColoour * sourceAlpha + destinationColour
            case ParticleBlendMode.AlphaAdditive:
                runtimeMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                runtimeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                break;
        }

    }

    //Helper for parameter sending code, there was visible init lag as buffer was initially created in start and compute dispatch in update
    void SendShaderParameters(float dt)
    {

        // --- Dispatch Compute Shader parameters every frame ---
        //deltaTime required for motion.
        computeShader.SetFloat("deltaTime", dt);
        computeShader.SetInt("_ParticleCount", preset.particleCount); //Guard against extra threads, sometimes theres extra threads when particle count is not evenly / 256.

        //Every update refresh emitter transform
        //Tell dead particles where to respawn
        Transform spawnTransform = particleSpawn.transform;

        computeShader.SetVector("_EmitterPosition", spawnTransform.position);
        computeShader.SetVector("_EmitterRight", spawnTransform.right);
        computeShader.SetVector("_EmitterUp", spawnTransform.up);
        computeShader.SetVector("_EmitterForward", spawnTransform.forward);

        //Direction
        //Local transform read
        Vector3 baseDirectionWorld = particleSpawn.transform.TransformDirection(Direction.baseDirection.normalized);
        
        computeShader.SetVector("_BaseDirection", baseDirectionWorld);
        computeShader.SetInt("_DirectionMode", (int)Direction.directionMode);
        computeShader.SetFloat("_DirectionSpeed", Direction.speed);
        computeShader.SetFloat("_DirectionSpeedRandomness", Direction.speedRandomness);
        //computeShader.SetVector("_BaseDirection", Direction.baseDirection);
        computeShader.SetFloat("_DirectionConeAngle", Direction.coneAngle);

        //Appearance
        //Colour
        computeShader.SetVector("_StartColour", Appearance.startColour);
        computeShader.SetVector("_EndColour", Appearance.endColour);
        //Size
        computeShader.SetFloat("_MaxSize", Appearance.maxSize);
        computeShader.SetFloat("_MinSize", Appearance.minSize);
        //Texture
        runtimeMaterial.SetVector("_TextureScrollSpeed", Appearance.textureScrollSpeed);
        //Stretching
        runtimeMaterial.SetFloat("_StretchByVelocity", Appearance.stretchByVelocity ? 1f : 0f);
        runtimeMaterial.SetFloat("_StretchAmount", Appearance.stretchAmount);
        runtimeMaterial.SetFloat("_MaxStretch", Appearance.maxStretch);

        //Lifetime
        computeShader.SetInt("_Respawn", Lifetime.respawn ? 1 : 0);
        computeShader.SetFloat("_MinLifetime", Lifetime.minLifetime);
        computeShader.SetFloat("_MaxLifetime", Lifetime.maxLifetime);

        //Emission shape
        //This line takes the enum from SO and passes the values of its members to compute shader as ints e.g. 0 == point, 1 == box
        computeShader.SetInt("_EmissionShape", (int)Emission.shape);
        computeShader.SetVector("_BoxSize", Emission.boxSize);
        computeShader.SetFloat("_SphereRadius", Emission.sphereRadius);

        //Forces
        if (Forces != null)
        {
            computeShader.SetInt("_ForceMask", (int)Forces.activeForces);
            computeShader.SetFloat("_GravityStrength", Forces.gravityStrength);
            computeShader.SetFloat("_Drag", Forces.drag);

            //Local transform read
            Vector3 windDirection = particleSpawn.transform.TransformDirection(Forces.windDirection.normalized);
            computeShader.SetVector("_Wind", windDirection * Forces.windStrength);
        }
        else
        {
            computeShader.SetInt("_ForceMask", 0);
            computeShader.SetFloat("_GravityStrength", 0f);
            computeShader.SetVector("_Wind", Vector3.zero);
            computeShader.SetFloat("_Drag", 0f);
        }

    }

    void Start()
    {
        //Init
        float minLife = 1f;
        float maxLife = 5f;

        //Get emitter world position
        Vector3 particleSpawnLocation = particleSpawn.transform.position;

        //Each system runs a different material instance
        runtimeMaterial = new Material(baseRenderMaterial);

        //Hook in appearance scriptable object
        if (Appearance != null && Appearance.particleTexture != null)
        {

            //Send texture from SO to shader material
            runtimeMaterial.SetTexture("_MainTex", Appearance.particleTexture);

        }


        if (Lifetime != null)
        {
            minLife = Lifetime.minLifetime;
            maxLife = Lifetime.maxLifetime;
        }

        //Creating initial particle array, generate initial value before uploading to the GPU (seed GPU buffer with data,
        //as GPU doesn't generate initial values).
        Particle[] particles = new Particle[preset.particleCount];
        for (int i = 0; i < preset.particleCount; i++)
        {

            particles[i].position = particleSpawnLocation;
            particles[i].velocity = Vector3.zero;
            particles[i].lifetime = Random.Range(minLife, maxLife);
            particles[i].size = Random.Range(Appearance.minSize, Appearance.maxSize);
            //Start invis so that the init doesn't effect visuals, it just sets up the particles to be taken over by GPU
            particles[i].colour = Color.clear;

            //Start as not yet spawned
            particles[i].hasSpawned = 0f;

            if (Lifetime != null && Lifetime.burstOnStart)
            {
                particles[i].age = particles[i].lifetime + 1f;
                particles[i].hasSpawned = 0f;
            }
            else if (Lifetime != null && Lifetime.randomiseInitialAge)
            {
                particles[i].age = Random.Range(0f, particles[i].lifetime);
                particles[i].hasSpawned = 1f;
            }
            else
            {
                particles[i].age = 0f;
                particles[i].hasSpawned = 1f;
            }

        }

        //Create GPU buffer. Marshal.SizeOf returns the number of bytes the struct takes in memory. Just tells Unity
        //allocate 56 bytes per particle on the GPU. Simply, gets the size, in bytes, of one particle as
        //GPU buffer needs to know, how many elements it holds and how large each element is.
        //https://docs.unity3d.com/6000.3/Documentation/ScriptReference/ComputeBuffer-stride.html
        //Marshal specifically exists for conversion between managed C# code and unmanaged memory (native used by GPU).
        //This helps avoid memory mismatch when the stride changes size.
        int stride = Marshal.SizeOf(typeof(Particle));
        Debug.Log("Stride = " + stride); //should be 56

        //GPU memory buffer, sends 56 byte struct to GPU as an array.
        //Compute shader cant access CPU memory, requires GPU only memory structures, therefore allocated GPU memory and uploads CPU particle array into it.
        //Before this, particles only exist in CPU memory, post this, GPU has a copy it can simulate / render.
        particleBuffer = new ComputeBuffer(preset.particleCount, stride);
        particleBuffer.SetData(particles);

        //Bind the buffer to the compute shader. Basically, whenever CSMain in Compute shader references particles array,]
        //use this specific buffer, particleBuffer
        kernel = computeShader.FindKernel("CSMain");
        computeShader.SetBuffer(kernel, "particles", particleBuffer);

        ApplyBlendMode();

        //Bind samr buffer to rendering shader, tells the vertex shader where particle positons are. Render shader
        //accesses GPU memory directly
        runtimeMaterial.SetBuffer("particles", particleBuffer);
             

        //Calculate how many thread groups to run on. E.g. compute shader is 256, 1, 1 meaning each group simulates
        //256 particles, so e.g. 100,000 / 256 = 391 groups.
        int groups = Mathf.CeilToInt(preset.particleCount / 256f);

        //Prewarm particles
        for (int i = 0; i < preset.prewarmSteps; i++)
        {
            SendShaderParameters(1f / 60f);
            //Rebind buffer in prewarm for multi systems
            computeShader.SetBuffer(kernel, "particles", particleBuffer);
            //So Unity does effectively, 391 groups * 256 threads = 100,096 threads.
            //Tell GPU to run CSMain for all thread groups "GPU, run the particle update program now"
            computeShader.Dispatch(kernel, groups, 1, 1);

        }

    }

    void Update()
    {

        //Read data every frame
        SendShaderParameters(Time.deltaTime);

        //Rebind buffer every frame for multi systems
        computeShader.SetBuffer(kernel, "particles", particleBuffer);

        int groups = Mathf.CeilToInt(preset.particleCount / 256f);
        computeShader.Dispatch(kernel, groups, 1, 1);

    }

    //Rendering the particles when camera renders the object
    //Issues procedural draw call after simulation
    //https://docs.unity3d.com/ScriptReference/MonoBehaviour.OnRenderObject.html
    private void OnRenderObject()
    {

        if (runtimeMaterial == null || particleBuffer == null)
        {
            return;
        }

        runtimeMaterial.SetBuffer("particles", particleBuffer);

        //Draw particleCount points using GPU buffer to fetch their positions. Purely GPU driven rendering.
        runtimeMaterial.SetPass(0);

        //6 vertices per particle for 2 triangles per quad as MeshTopology.Triangles interprets every 3 vertices as separate triangles
        //DrawProceduralNow is for drawing without mesh vertex buffer, therefore, generating quads via SV_VertexID.
        //DrawProceduralNow is the key to this all working, asks the GPU to draw quads at particle positions
        //https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Graphics.DrawProceduralNow.html
        Graphics.DrawProceduralNow(MeshTopology.Triangles, preset.particleCount * 6);

    }

    private void OnDestroy()
    {

        particleBuffer?.Dispose();

        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);

        }
    }
}
