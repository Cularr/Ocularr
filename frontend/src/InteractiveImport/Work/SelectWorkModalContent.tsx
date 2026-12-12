import React, { useCallback, useMemo, useState } from 'react';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import TextInput from 'Components/Form/TextInput';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Scroller from 'Components/Scroller/Scroller';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import { kinds, scrollDirections } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import { useSingleSeries } from 'Series/useSeries';
import { CheckInputChanged, InputChanged } from 'typings/inputs';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import getChapterLabel from 'Work/getChapterLabel';
import { getCoveredWorks, getYearVolumeIds } from 'Work/getChildWorks';
import useWorks from 'Work/useWorks';
import Work from 'Work/Work';
import {
  setWorkSelectionSort,
  useWorkSelectionOptions,
} from 'Work/workSelectionOptionsStore';
import { getWorkTerm } from 'Work/workTerms';
import getWorkTree from './getWorkTree';
import SelectWorkRow from './SelectWorkRow';
import styles from './SelectWorkModalContent.module.css';

const columns = [
  {
    name: 'number',
    label: '#',
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'title',
    label: () => translate('Title'),
    isVisible: true,
  },
  {
    name: 'releaseDate',
    label: () => translate('ReleaseDate'),
    isVisible: true,
  },
];

export interface SelectedWork {
  id: number;
  works: Work[];
}

function isMatch(
  item: Work,
  filter: string,
  filterNumber: number,
  seriesTitle?: string
) {
  const label = getChapterLabel(item) || `${item.volumeNumber ?? ''}`;

  return (
    (item.title ?? '').toLowerCase().includes(filter) ||
    (label
      ? label.toLowerCase() === filter
      : (seriesTitle ?? '').toLowerCase().includes(filter)) ||
    item.number === filterNumber
  );
}

interface SelectWorkModalContentProps {
  selectedIds: number[] | string[];
  seriesId?: number;
  volumeNumbers?: number[];
  volumeIds?: number[];
  selectedDetails?: string;
  isSequential: boolean;
  modalTitle: string;
  onWorksSelect(selectedWorks: SelectedWork[]): unknown;
  onModalClose(): unknown;
}

function useSelectableWorks(
  seriesId: number | undefined,
  volumeNumbers: number[] = [],
  volumeIds: number[] = []
) {
  const isByVolume = volumeIds.length > 0;
  const isMultiVolume = !isByVolume && volumeNumbers.length > 1;

  const result = useWorks({
    seriesId,
    volumeNumber: isByVolume || isMultiVolume ? undefined : volumeNumbers[0],
    isSelection: true,
  });

  const data = useMemo(() => {
    const yearVolumeIds = getYearVolumeIds(result.data);
    const scoped = isByVolume
      ? getCoveredWorks(result.data, volumeIds)
      : result.data;
    const works = scoped.filter(
      ({ id, kind }) => kind !== 'volume' && !yearVolumeIds.has(id)
    );

    return isMultiVolume
      ? works.filter((e) => volumeNumbers.includes(e.volumeNumber ?? -1))
      : works;
  }, [result.data, isByVolume, isMultiVolume, volumeIds, volumeNumbers]);

  const { sortKey, sortDirection } = useWorkSelectionOptions();
  const showVolumeNumber = volumeNumbers.length !== 1;

  const items = useMemo(() => {
    const { data: sorted } = clientSideFilterAndSort<Work>(data, {
      sortKey,
      sortDirection,
    });

    const ordered = showVolumeNumber
      ? [...sorted].sort(
          (a, b) => (a.volumeNumber ?? 0) - (b.volumeNumber ?? 0)
        )
      : sorted;

    if (sortKey === 'number' && sortDirection === 'ascending') {
      return getWorkTree(ordered);
    }

    return ordered.map((work) => ({ work, depth: 0 }));
  }, [data, sortKey, sortDirection, showVolumeNumber]);

  const orderedWorks = useMemo(() => items.map(({ work }) => work), [items]);

  return { ...result, data, items, orderedWorks };
}

function SelectWorkModalContentInner(props: SelectWorkModalContentProps) {
  const {
    selectedIds,
    seriesId,
    volumeNumbers,
    volumeIds,
    selectedDetails,
    isSequential,
    modalTitle,
    onWorksSelect,
    onModalClose,
  } = props;

  const [filter, setFilter] = useState('');

  const { isFetching, isFetched, data, items, error } = useSelectableWorks(
    seriesId,
    volumeNumbers,
    volumeIds
  );
  const showVolumeNumber = (volumeNumbers?.length ?? 0) !== 1;
  const series = useSingleSeries(seriesId);
  const { chapterTerm, title: seriesTitle } = series ?? {};
  const workTerm = getWorkTerm('chapter', chapterTerm);

  const { sortKey, sortDirection } = useWorkSelectionOptions();

  const {
    allSelected,
    allUnselected,
    selectedCount: selectedWorksCount,
    getSelectedIds,
    selectAll,
    unselectAll,
  } = useSelect<Work>();

  const filterNumber = parseFloat(filter);
  const errorMessage = getErrorMessage(
    error,
    translate('WorksOfKindLoadError', { kind: workTerm.pluralLowercase() })
  );
  const selectedCount = selectedIds.length;
  const selectionIsValid =
    selectedWorksCount > 0 && selectedWorksCount % selectedCount === 0;

  const onFilterChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setFilter(value.toLowerCase());
    },
    [setFilter]
  );

  const onSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const onSortPress = useCallback(
    (newSortKey: string, newSortDirection?: SortDirection) => {
      setWorkSelectionSort({
        sortKey: newSortKey,
        sortDirection: newSortDirection,
      });
    },
    []
  );

  const onWorksSelectWrapper = useCallback(() => {
    const workIds: number[] = getSelectedIds();

    const selectedWorks = data.reduce((acc: Work[], item) => {
      if (workIds.indexOf(item.id) > -1) {
        acc.push(item);
      }

      return acc;
    }, []);

    const worksPerFile = selectedWorks.length / selectedIds.length;
    const sortedWorks = selectedWorks.sort((a, b) => {
      return (a.volumeNumber ?? 0) - (b.volumeNumber ?? 0);
    });

    const mappedWorks = selectedIds.map((id, index): SelectedWork => {
      const startingIndex = index * worksPerFile;
      const works = sortedWorks.slice(
        startingIndex,
        startingIndex + worksPerFile
      );

      return {
        id: id as number,
        works,
      };
    });

    onWorksSelect(mappedWorks);
  }, [selectedIds, data, getSelectedIds, onWorksSelect]);

  let details = selectedDetails;

  if (!details) {
    details =
      selectedCount > 1
        ? translate('CountSelectedFiles', { selectedCount })
        : translate('CountSelectedFile', { selectedCount });
  }

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('SelectChaptersModalTitle', {
          modalTitle,
          kind: workTerm.plural(),
        })}
      </ModalHeader>

      <ModalBody
        className={styles.modalBody}
        scrollDirection={scrollDirections.NONE}
      >
        <TextInput
          className={styles.filterInput}
          placeholder={translate('FilterWorksOfKindPlaceholder', {
            kind: workTerm.pluralLowercase(),
          })}
          name="filter"
          value={filter}
          autoFocus={true}
          onChange={onFilterChange}
        />

        <Scroller className={styles.scroller} autoFocus={false}>
          {isFetching ? <LoadingIndicator /> : null}

          {error ? <div>{errorMessage}</div> : null}

          {isFetched && !!items.length ? (
            <Table
              columns={columns}
              selectAll={true}
              allSelected={allSelected}
              allUnselected={allUnselected}
              sortKey={sortKey}
              sortDirection={sortDirection}
              onSortPress={onSortPress}
              onSelectAllChange={onSelectAllChange}
            >
              <TableBody>
                {items.map(({ work: item, depth }) => {
                  return isMatch(item, filter, filterNumber, seriesTitle) ? (
                    <SelectWorkRow
                      key={item.id}
                      id={item.id}
                      kind={item.kind}
                      volumeNumber={item.volumeNumber}
                      number={item.number}
                      numberLabel={item.numberLabel}
                      absoluteNumber={item.absoluteNumber}
                      title={item.title}
                      releaseDate={item.releaseDate}
                      isSequential={isSequential}
                      showVolumeNumber={showVolumeNumber}
                      chapterTerm={chapterTerm}
                      seriesTitle={seriesTitle}
                      depth={filter ? 0 : depth}
                    />
                  ) : null;
                })}
              </TableBody>
            </Table>
          ) : null}

          {isFetched && !data.length
            ? translate('NoWorksInThisVolume', {
                kind: workTerm.pluralLowercase(),
              })
            : null}
        </Scroller>
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.details}>{details}</div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <Button
            kind={kinds.SUCCESS}
            isDisabled={!selectionIsValid}
            onPress={onWorksSelectWrapper}
          >
            {translate('SelectChapters', { kind: workTerm.plural() })}
          </Button>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

function SelectWorkModalContent(props: SelectWorkModalContentProps) {
  const { orderedWorks } = useSelectableWorks(
    props.seriesId,
    props.volumeNumbers,
    props.volumeIds
  );

  return (
    <SelectProvider items={orderedWorks}>
      <SelectWorkModalContentInner {...props} />
    </SelectProvider>
  );
}

export default SelectWorkModalContent;
