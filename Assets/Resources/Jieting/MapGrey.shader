Shader "Hidden/Shachang/MapGrey"
{
    Properties { _MainTex ("Atlas", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv);
                fixed light = dot(color.rgb, fixed3(.299, .587, .114));
                return fixed4(light, light, light, color.a * .85);
            }
            ENDCG
        }
    }
}
