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

export default getChildWorks;

export function getEditionWorks(works: readonly Work[]) {
  return works.filter((work) => work.inEdition);
}
