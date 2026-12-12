import Work, { WorkKind } from 'Work/Work';

export interface WorkTreeItem {
  work: Work;
  depth: number;
}

const rootKinds: WorkKind[] = ['volume', 'magazine'];

function isRoot({ kind }: Work) {
  return rootKinds.includes(kind);
}

export default function getWorkTree(works: Work[]): WorkTreeItem[] {
  const worksById = new Map<number, Work>();
  const positions = new Map<number, number>();
  const childrenById = new Map<number, Work[]>();
  const topLevel: Work[] = [];

  works.forEach((work, index) => {
    worksById.set(work.id, work);
    positions.set(work.id, index);
  });

  works.forEach((work) => {
    const parents = isRoot(work)
      ? []
      : work.parentWorkIds.flatMap((id) => worksById.get(id) ?? []);
    const chapter =
      work.kind === 'partialChapter'
        ? parents.find(({ kind }) => kind === 'chapter')
        : undefined;
    const roots = parents
      .filter(isRoot)
      .sort((a, b) => (positions.get(a.id) ?? 0) - (positions.get(b.id) ?? 0));
    const parent =
      chapter ??
      roots.find(({ inEdition }) => inEdition) ??
      roots.find(({ volumeNumber }) => volumeNumber === work.volumeNumber) ??
      roots[0];

    if (parent) {
      childrenById.set(parent.id, [
        ...(childrenById.get(parent.id) ?? []),
        work,
      ]);
    } else {
      topLevel.push(work);
    }
  });

  const result: WorkTreeItem[] = [];

  const add = (work: Work, depth: number) => {
    result.push({ work, depth });

    (childrenById.get(work.id) ?? []).forEach((child) => add(child, depth + 1));
  };

  [
    ...topLevel.filter(isRoot),
    ...topLevel.filter((work) => !isRoot(work)),
  ].forEach((work) => add(work, 0));

  return result;
}
