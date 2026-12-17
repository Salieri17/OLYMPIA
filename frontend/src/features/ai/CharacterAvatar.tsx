import { AvatarPreview } from '../avatar/AvatarPreview';

interface CharacterAvatarProps {
  name: string;
  bodyCode: string;
  faceCode: string;
  outfitCode: string;
  hatCode?: string | null;
  accessoryCode?: string | null;
  backpackCode?: string | null;
  effectCode?: string | null;
  bodyColor: string;
  outfitColor: string;
  material: string;
  animation: string;
  size?: 'sm' | 'md' | 'lg';
}

const sizeClasses = {
  sm: 'w-14',
  md: 'w-36',
  lg: 'w-64',
} as const;

/**
 * Los personajes IA usan el mismo motor modular de avatar que los usuarios
 * (AvatarPreview), pero con una apariencia canónica fija definida en backend.
 */
export function CharacterAvatar({
  name,
  bodyCode,
  faceCode,
  outfitCode,
  hatCode,
  accessoryCode,
  backpackCode,
  effectCode,
  bodyColor,
  outfitColor,
  material,
  animation,
  size = 'md',
}: CharacterAvatarProps) {
  return (
    <div className={`relative shrink-0 ${sizeClasses[size]}`}>
      <AvatarPreview
        bodyCode={bodyCode}
        faceCode={faceCode}
        outfitCode={outfitCode}
        hatCode={hatCode}
        accessoryCode={accessoryCode}
        backpackCode={backpackCode}
        effectCode={effectCode}
        bodyColor={bodyColor}
        outfitColor={outfitColor}
        material={material}
        animation={animation}
        ariaLabel={`${name}, personaje IA`}
      />
      <span className="absolute -right-1 -top-1 z-10 rounded-full bg-lime px-1.5 py-0.5 text-[9px] font-extrabold text-[#171526] shadow">
        IA
      </span>
    </div>
  );
}
