import type { Metadata } from "next";
import "./globals.css";
import { Header } from "@/components/Header";
import { Providers } from "@/components/Providers";

export const metadata: Metadata = {
  title: { default: "Island Rentals — monthly rentals on Koh Phangan, Koh Samui and Koh Tao", template: "%s · Island Rentals" },
  description: "Find a house, villa or studio for a month or longer on the islands. Verified owners, real filters, a map.",
};

/** Applies the last chosen look before the first paint (no flash); the profile setting takes over once loaded. */
const THEME_BOOT = `try{var s=localStorage.getItem("rental.style");if(s==="notes"||s==="nomad"||s==="lagoon")document.documentElement.dataset.theme=s}catch(e){}`;

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    // data-theme is set before paint by the script below, so the server markup differs on purpose.
    <html lang="en" data-theme="lagoon" suppressHydrationWarning>
      <head>
        <link rel="preconnect" href="https://fonts.googleapis.com" />
        {/* The root layout wraps every page, so the fonts do load everywhere (the rule targets the old pages router). */}
        {/* eslint-disable-next-line @next/next/no-page-custom-font */}
        <link
          rel="stylesheet"
          href="https://fonts.googleapis.com/css2?family=Bricolage+Grotesque:opsz,wght@12..96,700;12..96,800&family=Inter:wght@400;500;600;700&family=Space+Grotesk:wght@500;700&display=swap"
        />
        <script dangerouslySetInnerHTML={{ __html: THEME_BOOT }} />
      </head>
      <body className="min-h-screen bg-slate-50 text-slate-900 antialiased">
        <Providers>
          <Header />
          <main className="mx-auto max-w-6xl px-4 py-6">{children}</main>
        </Providers>
      </body>
    </html>
  );
}
