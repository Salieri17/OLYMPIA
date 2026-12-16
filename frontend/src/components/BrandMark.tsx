interface BrandMarkProps {
  className?: string;
}

export function BrandMark({ className }: BrandMarkProps) {
  return (
    <svg
      viewBox="0 0 40 40"
      className={className}
      aria-hidden="true"
      focusable="false"
    >
      <rect width="40" height="40" rx="13" fill="#6C4DF6" />
      <path
        d="M11.5 28 20 10l8.5 18"
        fill="none"
        stroke="#F8F5EE"
        strokeWidth="3.4"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <path
        d="M15.5 22.5h9"
        fill="none"
        stroke="#F8F5EE"
        strokeWidth="3"
        strokeLinecap="round"
      />
      <circle cx="28" cy="12" r="3.4" fill="#C8F169" />
    </svg>
  );
}
