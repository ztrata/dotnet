import { Hero, HeroBackground, HeroDescription, HeroHeader, HeroTitle } from '@/components/sections/hero'
import dotnet from "@/assets/dotnet.svg"
import inertia from '@/assets/inertia.svg'
import react from '@/assets/react.svg'
import ztrata from "@/assets/ztrata.svg"
import bg from "@/assets/bg.webp"
import { Head } from '@inertiajs/react'

const technologies = [
  { name: ".NET", src: dotnet },
  { name: 'Ztrata', src: ztrata },
  { name: 'React', src: react },
  { name: 'Inertia', src: inertia },
]

export default function Home({ message }: { message: string }) {
  return (
    <>
      <Head title={message} />
      <Hero className="flex min-h-svh flex-col justify-center">
        <HeroBackground>
          <img
            src={bg}
            width={1280}
            height={853}
            className="absolute bottom-0 h-[60%] w-full object-cover object-bottom dark:hidden"
          />
          <div className="absolute inset-0 bg-linear-to-b from-background via-background via-45% to-transparent" />
        </HeroBackground>
        <HeroHeader className="max-w-sm!">
          <HeroTitle className="text-3xl!">{message}</HeroTitle>
          <HeroDescription>Build reactive apps with full-stack page routing and UI using React and Inertia</HeroDescription>
          <div className="mt-4 flex flex-col items-center gap-3">
            <p className="text-sm text-muted-foreground">
              Built with
            </p>
            <ul className="flex items-center justify-center gap-6">
              {technologies.map((technology) => (
                <li key={technology.name}>
                  <img
                    src={technology.src}
                    alt={technology.name}
                    className="pointer-events-none h-7 w-auto select-none"
                  />
                </li>
              ))}
            </ul>
          </div>
        </HeroHeader>
      </Hero>
    </>
  )
}
