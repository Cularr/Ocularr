import Work from './Work';

function getChildWorks(works: readonly Work[], parentWorkId: number) {
  return works.filter((work) => work.parentWorkIds.includes(parentWorkId));
}

export default getChildWorks;
