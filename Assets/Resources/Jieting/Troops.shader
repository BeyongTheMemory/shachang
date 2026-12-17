Shader "Jieting/Troops" {
    Properties {
        _Commanders ("Commanders", 2D) = "white" {}
        _Vanguard ("Vanguard", 2D) = "white" {}
        _Return ("Return", 2D) = "white" {}
        _Defeat ("Defeat", 2D) = "white" {}
        _Riders ("Riders", 2D) = "white" {}
        _Flanks ("Flanks", 2D) = "white" {}
    }
    SubShader {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Commanders, _Vanguard, _Return, _Flanks, _Riders, _Defeat;
            struct Varyings {
                float4 position : SV_POSITION;
                float3 uv : TEXCOORD0;
                fixed4 tint : COLOR;
            };
            Varyings vert(float4 vertex : POSITION, float3 uv : TEXCOORD0, fixed4 c : COLOR) {
                Varyings o;
                o.position=UnityObjectToClipPos(vertex);
                o.uv=uv;
                o.tint=c;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target {
                float2 uv=i.uv.xy;
                if(i.uv.z>5.5) {
                    float d=abs(length(uv*2-1)-.82);
                    return fixed4(.42,1,.61,.93*(1-smoothstep(0,.09,d))+.26*(1-smoothstep(0,.18,d)));
                }
                fixed4 pixel;
                if(i.uv.z<.5) pixel=tex2D(_Commanders,uv);
                else if(i.uv.z<1.5) pixel=tex2D(_Vanguard,uv);
                else if(i.uv.z<2.5) pixel=tex2D(_Return,uv);
                else if(i.uv.z<3.5) pixel=tex2D(_Flanks,uv);
                else if(i.uv.z<4.5) pixel=tex2D(_Riders,uv);
                else pixel=tex2D(_Defeat,uv);
                half opacity=smoothstep(.12,.88,pixel.a);
                if(i.tint.a<.5) return fixed4(i.tint.rgb,opacity*i.tint.a);
                // Retain the faction colors after the small-scale mip levels mix
                // the metal and fabric. Neutral details keep their silver edges.
                half3 color=pixel.rgb;
                half teal=saturate((color.g-color.r)*10);
                half red=saturate((color.r-color.g)*7)*saturate((color.b-color.g+.10)*10);
                color=lerp(color,color*half3(.50,1.35,1.29),teal);
                color=lerp(color,color*half3(1.27,.79,.74),red);
                color=saturate((color-.37)*1.14+.38);
                return fixed4(lerp(color,half3(1,.79,.47),1-i.tint.a),opacity);
            }
            ENDCG
        }
    }
}
