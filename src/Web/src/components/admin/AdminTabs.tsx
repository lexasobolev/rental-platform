import Link from "next/link";

const TABS = [
  { href: "/moderation", label: "Reports" },
  { href: "/moderation/users", label: "Users" },
  { href: "/moderation/log", label: "Action log" },
] as const;

/** Navigation between the moderator pages; `current` is the href of the open tab. */
export function AdminTabs({ current }: { current: (typeof TABS)[number]["href"] }) {
  return (
    <nav aria-label="Admin" className="flex gap-1 border-b border-slate-200">
      {TABS.map((t) => (
        <Link
          key={t.href}
          href={t.href}
          aria-current={t.href === current ? "page" : undefined}
          className={`rounded-t px-3 py-2 text-sm ${t.href === current ? "border border-b-white border-slate-200 bg-white font-medium" : "text-slate-600 hover:text-slate-900"}`}
        >
          {t.label}
        </Link>
      ))}
    </nav>
  );
}
