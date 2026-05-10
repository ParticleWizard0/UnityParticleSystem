using System.Runtime.InteropServices;
using UnityEngine;

//useful https://thebookofshaders.com/

//C# script create particles, uploads them and issues the draw call

//Compute shader update particle motion and lifetime every frame. Using compute Buffer is good in Unity as its a GPU buffer that can be used by compute and regular shaders and default compute buffers map to StructuredBuffer in HLSL.
//Each GPU thread updates one particle's values e.g. velocity every frame.

//Render shader reads the same particle buffer and turns each particle into a camera facing quad using SV_VertexID.This matches Graphics.DrawProceduralNow which draws geometry on the GPU without vertex or index buffers.
//Every frame render shader reads particle centres from the same buffer and expands each one into a quad. DrawProceduralNow allows drawing straight from buffer i.e. no mesh needed.

//This script creates intial particle data on CPU, uploads to GPU, runs compute shader each frame and draw particles procedurally with the rendering shader.
public class ParticleSystemGPU : MonoBehaviour
{

    [Header("Scripts")]
    [SerializeField] ComputeShader computeShader;
    [SerializeField] Material renderMaterial;

    [SerializeField] int particleCount = 100000; //Fixed particle pool system, its allocated once, particles are only ever reused

    [SerializeField] GameObject particleSpawn;

    [Header("Billboard Settings")]
    [SerializeField] float minSize = 0.05f;
    [SerializeField] float maxSize = 0.15f;

    [Header("Scriptable Objects")]
    [SerializeField] AppearanceModule appearanceModule;
    [SerializeField] LifetimeModule lifetimeModule;
    [SerializeField] EmissionModule emissionModule;

    //Stores all particle structs
    ComputeBuffer particleBuffer;
    int kernel;

    //Struct for each particle, has to match compute shader and render shader byte for byte (STRIDE)
    //https://docs.unity3d.com/6000.3/Documentation/ScriptReference/ComputeBufferType.Structured.html
    struct Particle
    {

        public Vector3 position; //12b
        public Vector3 velocity; //12b
        public float lifetime; //4b
        public float age; //4b
        public float size; //4b
        public Vector4 colour; //16b

        //Total stride = 52b

    }

    void Start()
    {
        //Init
        float minLife = 1f;
        float maxLife = 5f;

        //Get emitter world position
        Vector3 particleSpawnLocation = particleSpawn.transform.position;

        //Hook in scriptable object
        if (appearanceModule != null && appearanceModule.particleTexture != null)
        {

            renderMaterial.SetTexture("_MainTex", appearanceModule.particleTexture);

        }

        if (lifetimeModule != null)
        {
            minLife = lifetimeModule.minLifetime;
            maxLife = lifetimeModule.maxLifetime;
        }

        //Creating initial particle array, generate initial value before uploading to the GPU (seed GPU buffer with data,
        //as GPU doesn't generate initial values).
        Particle[] particles = new Particle[particleCount];
        for (int i = 0; i < particleCount; i++)
        {

            particles[i].position = Random.insideUnitSphere * 2f + particleSpawnLocation; //NEED SWAPPING TO EMISSION SHAPE
            particles[i].velocity = Random.insideUnitSphere * 2f;

            //Lifetime
            particles[i].lifetime = Random.Range(minLife, maxLife);

            if (lifetimeModule != null && lifetimeModule.randomiseInitialAge)
            {
                particles[i].age = Random.Range(0f, particles[i].lifetime);
            }
            else
            {
                particles[i].age = 0f;
            }

            particles[i].size = Random.Range(minSize, maxSize);

            //Colour
            particles[i].colour = appearanceModule != null ? appearanceModule.startColour : Color.white; //Initialise with SO colour ternary

        }

        //Create GPU buffer. Marshal.SizeOf returns the number of bytes the struct takes in memory. Just tells Unity
        //allocate 32 bytes per particle on the GPU. Simply, gets the size, in bytes, of one particle as
        //GPU buffer needs to know, how many elements it holds and how large each element is.
        //https://docs.unity3d.com/6000.3/Documentation/ScriptReference/ComputeBuffer-stride.html
        //Marshal specifically exists for conversion between managed C# code and unmanaged memory (native used by GPU).
        //This helps avoid memory mismatch when the stride changes size.
        int stride = Marshal.SizeOf(typeof(Particle));
        Debug.Log("Stride = " + stride); //should be 52

        //GPU memory buffer, sends 32 byte struct to GPU as an array.
        //Compute shader cant access CPU memory, requires GPU only memory structures, therefore allocated GPU memory and uploads CPU particle array into it.
        //Before this, particles only exist in CPU memory, post this, GPU has a copy it can simulate / render.
        particleBuffer = new ComputeBuffer(particleCount, stride);
        particleBuffer.SetData(particles);

        //Bind the buffer to the compute shader. Basically, whenever CSMain in Compute shader references particles array,]
        //use this specific buffer, particleBuffer
        kernel = computeShader.FindKernel("CSMain");
        computeShader.SetBuffer(kernel, "particles", particleBuffer);

        //Bind samr buffer to rendering shader, tells the vertex shader where particle positons are. Render shader
        //accesses GPU memory directly
        renderMaterial.SetBuffer("particles", particleBuffer);

    }

    void Update()
    {
                
        //Every update refresh emitter position
        Vector3 particleSpawnPosition = particleSpawn.transform.position;

        //Dispatch Compute Shader parameters every frame, deltaTime required for motion.
        computeShader.SetFloat("deltaTime", Time.deltaTime);
        computeShader.SetInt("_ParticleCount", particleCount); //Guard against extra threads, sometimes theres extra threads when particle count is not evenly / 256.
        computeShader.SetVector("_EmitterPosition", particleSpawnPosition); //Tell dead particles where to respawn

        //SOs sent to compute shader, maybe guard clause?
        //Colour
        computeShader.SetVector("_StartColour", appearanceModule.startColour);
        computeShader.SetVector("_EndColour", appearanceModule.endColour);

        //Lifetime
        computeShader.SetFloat("_MinLifetime", lifetimeModule.minLifetime);
        computeShader.SetFloat("_MaxLifetime", lifetimeModule.maxLifetime);

        //Emission shape
        //This line takes the enum from SO and passes the values of its members to compute shader as ints e.g. 0 == point, 1 == box
        computeShader.SetInt("_EmissionShape", (int)emissionModule.shape);
        computeShader.SetVector("_BoxSize", emissionModule.boxSize);
        computeShader.SetFloat("_SphereRadius", emissionModule.sphereRadius);
        computeShader.SetFloat("_ConeAngle", emissionModule.coneAngle);
        computeShader.SetFloat("_ConeSpeed", emissionModule.coneSpeed);
        computeShader.SetFloat("_RandomSpeed", emissionModule.randomSpeed);

        //Calculate how many thread groups to run on. E.g. compute shader is 256, 1, 1 meaning each group simulates
        //256 particles, so 100,000 / 256 = 391 groups.
        int groups = Mathf.CeilToInt(particleCount / 256f);

        //So Unity does effectively, 391 groups * 256 threads = 100,096 threads.
        //Tell GPU to run CSMain for all thread groups "GPU, run the particle update program now"
        computeShader.Dispatch(kernel, groups, 1, 1);

        

    }

    //Rendering the particles
    private void OnRenderObject()
    {

        //Draw particleCount points using GPU buffer to fetch their positions. Purely GPU driven rendering.
        renderMaterial.SetPass(0);

        //6 vertices per particle for 2 triangles per quad
        //DrawProceduralNow is for drawing without mesh vertex buffer, therefore, generating quads via SV_VertexID is a good fit.
        //DrawProceduralNow is the key to this all working
        Graphics.DrawProceduralNow(MeshTopology.Triangles, particleCount * 6);

        //OLD FOR POINTS
        //Graphics.DrawProceduralNow(MeshTopology.Points, particleCount);

        //Alternatively as in the project plan for future
        //Graphics.DrawMeshInstancedIndirect();

    }

    private void OnDestroy()
    {

        particleBuffer?.Dispose();

    }
}
