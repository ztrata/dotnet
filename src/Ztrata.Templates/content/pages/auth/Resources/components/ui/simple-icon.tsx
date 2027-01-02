import type { SimpleIcon as SimpleIconData } from "simple-icons";
import type { SVGProps } from "react";

const SimpleIcon = ({ icon, ...props }: SVGProps<SVGSVGElement> & { icon: SimpleIconData }) => (
  <svg viewBox="0 0 24 24" role="img" aria-label={icon.title} fill="currentColor" {...props}>
    <path d={icon.path} />
  </svg>
);

export { SimpleIcon };
