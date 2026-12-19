import { useId } from 'react';

interface AvatarPreviewProps {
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
  ariaLabel?: string;
}

const bodyPaths: Record<string, string> = {
  'body-round':
    'M120 30C165 30 188 65 188 105C188 150 178 225 120 235C62 225 52 150 52 105C52 65 75 30 120 30Z',
  'body-tall':
    'M120 22C158 22 176 58 176 102C176 154 172 230 120 240C68 230 64 154 64 102C64 58 82 22 120 22Z',
  'body-compact':
    'M120 42C170 42 198 78 198 118C198 160 180 222 120 228C60 222 42 160 42 118C42 78 70 42 120 42Z',
};

function bodyPathFor(code: string): string {
  return bodyPaths[code] ?? bodyPaths['body-round']!;
}

function safeHexColor(value: string | undefined, fallback: string): string {
  const trimmed = value?.trim() ?? '';
  return /^#[0-9a-fA-F]{6}$/.test(trimmed) ? trimmed : fallback;
}

function faceCenter(bodyCode: string): number {
  if (bodyCode === 'body-tall') {
    return 82;
  }
  if (bodyCode === 'body-compact') {
    return 98;
  }
  return 92;
}

function AvatarFace({ code, centerY }: { code: string; centerY: number }) {
  const eyeY = centerY - 4;
  const mouthY = centerY + 18;

  if (code === 'face-wink') {
    return (
      <g data-layer="face">
        <ellipse cx="99" cy={eyeY} rx="6.5" ry="8" fill="#171526" />
        <path
          d={`M135 ${eyeY + 2} Q141 ${eyeY - 4} 147 ${eyeY + 2}`}
          fill="none"
          stroke="#171526"
          strokeWidth="4"
          strokeLinecap="round"
        />
        <path
          d={`M106 ${mouthY} Q120 ${mouthY + 12} 134 ${mouthY}`}
          fill="none"
          stroke="#171526"
          strokeWidth="4.5"
          strokeLinecap="round"
        />
      </g>
    );
  }

  if (code === 'face-calm') {
    return (
      <g data-layer="face">
        <circle cx="99" cy={eyeY} r="5.5" fill="#171526" />
        <circle cx="141" cy={eyeY} r="5.5" fill="#171526" />
        <path
          d={`M110 ${mouthY + 2} Q120 ${mouthY + 5} 130 ${mouthY + 2}`}
          fill="none"
          stroke="#171526"
          strokeWidth="4.5"
          strokeLinecap="round"
        />
      </g>
    );
  }

  return (
    <g data-layer="face">
      <ellipse cx="99" cy={eyeY} rx="6.5" ry="8" fill="#171526" />
      <ellipse cx="141" cy={eyeY} rx="6.5" ry="8" fill="#171526" />
      <circle cx="101" cy={eyeY - 3} r="2" fill="#FDFBFF" />
      <circle cx="143" cy={eyeY - 3} r="2" fill="#FDFBFF" />
      <path
        d={`M106 ${mouthY} Q120 ${mouthY + 12} 134 ${mouthY}`}
        fill="none"
        stroke="#171526"
        strokeWidth="4.5"
        strokeLinecap="round"
      />
    </g>
  );
}

function AvatarOutfit({ code, color }: { code: string; color: string }) {
  if (code === 'outfit-student') {
    return (
      <g data-layer="outfit">
        <path d="M52 142 Q120 128 188 142 L192 245 H48 Z" fill={color} />
        <path d="M100 140 L120 158 L140 140" fill="none" stroke="#171526" strokeOpacity="0.25" strokeWidth="5" />
        <path d="M120 160 V236" stroke="#171526" strokeOpacity="0.18" strokeWidth="3" />
        <rect x="84" y="196" width="72" height="14" rx="7" fill="#171526" fillOpacity="0.12" />
      </g>
    );
  }

  if (code === 'outfit-creator') {
    return (
      <g data-layer="outfit">
        <path d="M56 140 Q120 130 184 140 L190 245 H50 Z" fill={color} />
        <path d="M96 136 L104 170 H136 L144 136 Z" fill="#FDFBFF" fillOpacity="0.82" />
        <path d="M102 142 V232 M138 142 V232" stroke="#171526" strokeOpacity="0.18" strokeWidth="5" />
        <rect x="102" y="190" width="36" height="28" rx="8" fill="#171526" fillOpacity="0.14" />
      </g>
    );
  }

  return (
    <g data-layer="outfit">
      <path d="M54 140 Q120 130 186 140 L192 245 H48 Z" fill={color} />
      <path d="M120 144 V236" stroke="#171526" strokeOpacity="0.2" strokeWidth="4" />
      <path d="M76 154 H100 M140 154 H164" stroke="#171526" strokeOpacity="0.15" strokeWidth="5" strokeLinecap="round" />
      <rect x="128" y="184" width="30" height="22" rx="7" fill="#171526" fillOpacity="0.12" />
    </g>
  );
}

function AvatarHat({ code }: { code: string }) {
  if (code === 'hat-cap') {
    return (
      <g data-layer="hat">
        <path d="M78 52 Q120 24 162 52 L158 64 Q120 48 82 64 Z" fill="#FDFBFF" />
        <path d="M152 60 Q196 60 204 74 Q190 82 154 74 Z" fill="#FDFBFF" />
        <circle cx="120" cy="34" r="5" fill="#C8F169" />
      </g>
    );
  }

  if (code === 'hat-beret') {
    return (
      <g data-layer="hat">
        <ellipse cx="122" cy="46" rx="62" ry="24" fill="#FF8B7B" transform="rotate(-8 122 46)" />
        <path d="M120 23 Q126 13 134 14" fill="none" stroke="#FF8B7B" strokeWidth="5" strokeLinecap="round" />
      </g>
    );
  }

  if (code === 'hat-crown') {
    return (
      <g data-layer="hat">
        <path d="M82 54 L90 24 L108 42 L120 18 L132 42 L150 24 L158 54 Z" fill="#F6C453" />
        <circle cx="120" cy="42" r="4.5" fill="#FF8B7B" />
      </g>
    );
  }

  return null;
}

function AvatarAccessory({ code }: { code: string }) {
  if (code === 'accessory-glasses') {
    return (
      <g data-layer="accessory" fill="none" stroke="#FDFBFF" strokeWidth="4">
        <circle cx="99" cy="88" r="17" />
        <circle cx="141" cy="88" r="17" />
        <path d="M116 88 H124 M82 84 L70 80 M158 84 L170 80" strokeLinecap="round" />
      </g>
    );
  }

  if (code === 'accessory-scarf') {
    return (
      <g data-layer="accessory">
        <path d="M78 132 Q120 150 162 132 L164 148 Q120 166 76 148 Z" fill="#8ED8FF" />
        <path d="M142 146 L152 196 L134 190 Z" fill="#8ED8FF" />
      </g>
    );
  }

  return null;
}

function AvatarBackpack({ code }: { code: string }) {
  if (code === 'backpack-satchel') {
    return (
      <g data-layer="backpack">
        <rect x="20" y="118" width="46" height="82" rx="16" fill="#FF8B7B" />
        <rect x="28" y="154" width="26" height="28" rx="8" fill="#171526" fillOpacity="0.16" />
      </g>
    );
  }

  if (code === 'backpack-trail') {
    return (
      <g data-layer="backpack">
        <rect x="14" y="108" width="52" height="98" rx="18" fill="#7DE3C3" />
        <rect x="20" y="96" width="40" height="18" rx="9" fill="#171526" fillOpacity="0.18" />
        <rect x="23" y="150" width="30" height="34" rx="9" fill="#171526" fillOpacity="0.14" />
      </g>
    );
  }

  return null;
}

function AvatarEffect({ code }: { code: string }) {
  if (code === 'effect-sparkles') {
    return (
      <g data-layer="effect" className="avatar-effect-pulse">
        <path d="M42 54 L46 66 L58 70 L46 74 L42 86 L38 74 L26 70 L38 66 Z" fill="#F6C453" />
        <path d="M200 92 L203 101 L212 104 L203 107 L200 116 L197 107 L188 104 L197 101 Z" fill="#C8F169" />
        <path d="M186 190 L189 199 L198 202 L189 205 L186 214 L183 205 L174 202 L183 199 Z" fill="#8ED8FF" />
      </g>
    );
  }

  if (code === 'effect-orbit') {
    return (
      <g data-layer="effect" className="avatar-effect-pulse">
        <ellipse
          cx="120"
          cy="132"
          rx="104"
          ry="42"
          fill="none"
          stroke="#8ED8FF"
          strokeWidth="4"
          strokeDasharray="14 12"
          transform="rotate(-18 120 132)"
        />
      </g>
    );
  }

  return null;
}

export function AvatarPreview({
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
  ariaLabel = 'Vista previa modular de tu avatar',
}: AvatarPreviewProps) {
  const clipId = useId();
  const bodyPath = bodyPathFor(bodyCode);
  const faceY = faceCenter(bodyCode);
  const animationClass = `avatar-animation-${animation}`;
  const resolvedBodyColor = safeHexColor(bodyColor, '#6C4DF6');
  const resolvedOutfitColor = safeHexColor(outfitColor, '#C8F169');

  return (
    <div className="relative mx-auto w-full max-w-[19rem]">
      <div
        aria-hidden="true"
        className="absolute inset-x-6 bottom-2 h-10 rounded-full bg-ink/15 blur-xl"
      />
      <div className={`relative ${animationClass}`}>
        <svg
          viewBox="0 0 240 260"
          className="h-auto w-full overflow-visible drop-shadow-[0_18px_18px_rgba(23,21,38,0.22)]"
          role="img"
          aria-label={ariaLabel}
          data-animation={animation}
          data-material={material}
        >
          <defs>
            <clipPath id={clipId}>
              <path d={bodyPath} />
            </clipPath>
            <linearGradient id={`${clipId}-gloss`} x1="0" y1="0" x2="1" y2="1">
              <stop offset="0%" stopColor="#FFFFFF" stopOpacity="0.55" />
              <stop offset="45%" stopColor="#FFFFFF" stopOpacity="0.05" />
              <stop offset="100%" stopColor="#000000" stopOpacity="0.12" />
            </linearGradient>
          </defs>

          <AvatarBackpack code={backpackCode ?? ''} />
          <AvatarEffect code={effectCode ?? ''} />

          <path data-layer="body" d={bodyPath} fill={resolvedBodyColor} />

          <g clipPath={`url(#${clipId})`}>
            <AvatarOutfit code={outfitCode} color={resolvedOutfitColor} />
            {material !== 'matte' ? (
              <path
                d={bodyPath}
                fill={`url(#${clipId}-gloss)`}
                opacity={material === 'metallic' ? 0.58 : 0.42}
              />
            ) : null}
          </g>

          <path
            d={bodyPath}
            fill="none"
            stroke="#171526"
            strokeOpacity="0.12"
            strokeWidth="2.5"
          />

          <AvatarFace code={faceCode} centerY={faceY} />
          <AvatarHat code={hatCode ?? ''} />
          <AvatarAccessory code={accessoryCode ?? ''} />
        </svg>
      </div>
    </div>
  );
}
