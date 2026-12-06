import { Suspense } from "react";
import { Thread } from "./Thread";

export default function ThreadPage({ params }: { params: Promise<{ id: string }> }) {
  return (
    <Suspense fallback={<p className="text-sm text-slate-500">Loading…</p>}>
      <ThreadLoader params={params} />
    </Suspense>
  );
}

async function ThreadLoader({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <Thread id={id} />;
}
