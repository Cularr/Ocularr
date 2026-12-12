import Work from './Work';

function getChildWorks(works: readonly Work[], parentWorkId: number) {
  return works.filter((work) => work.parentWorkIds.includes(parentWorkId));
}

export function getChildWorksByParentId(works: readonly Work[]) {
  const childWorksByParentId = new Map<number, Work[]>();

  works.forEach((work) => {
    work.parentWorkIds.forEach((parentWorkId) => {
      const children = childWorksByParentId.get(parentWorkId);

      if (children) {
        children.push(work);
      } else {
        childWorksByParentId.set(parentWorkId, [work]);
      }
    });
  });

  return childWorksByParentId;
}

export function getCoveredWorks<T extends Pick<Work, 'id' | 'parentWorkIds'>>(
  works: readonly T[],
  parentWorkIds: number[]
) {
  const covered = new Set(parentWorkIds);
  let pending = works.filter(({ id }) => !covered.has(id));
  let found = true;

  while (found) {
    const children = pending.filter((work) =>
      work.parentWorkIds.some((id) => covered.has(id))
    );

    children.forEach(({ id }) => covered.add(id));
    pending = pending.filter((work) => !children.includes(work));
    found = children.length > 0;
  }

  return works.filter(
    ({ id }) => covered.has(id) && !parentWorkIds.includes(id)
  );
}

export function getYearVolumeIds(works: readonly Work[]) {
  const volumeIds = new Set(
    works.filter(({ kind }) => kind === 'volume').map(({ id }) => id)
  );

  return new Set(
    works
      .filter(({ kind }) => kind === 'magazine')
      .flatMap(({ parentWorkIds }) =>
        parentWorkIds.filter((id) => volumeIds.has(id))
      )
  );
}

export default getChildWorks;

export function getEditionWorks(works: readonly Work[]) {
  return works.filter((work) => work.inEdition);
}
