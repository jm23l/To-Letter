using UnityEngine;
namespace LetterRun2D
{
    public static class ResidentArt
    {
        static Sprite[] sprites;
        public static Sprite Get(int job)
        {
            if(sprites==null)
            {
                var atlas=Resources.Load<Texture2D>("Sprites/resident_jobs");
                if(atlas==null)return Resources.Load<Sprite>("Sprites/courier_down");
                sprites=new Sprite[4];int w=atlas.width/2,h=atlas.height/2;
                for(int i=0;i<4;i++)sprites[i]=Sprite.Create(atlas,new Rect((i%2)*w,(i<2?1:0)*h,w,h),new Vector2(.5f,.5f),h*.9f,0,SpriteMeshType.FullRect);
            }
            return sprites[Mathf.Clamp(job,0,3)];
        }
    }
}
