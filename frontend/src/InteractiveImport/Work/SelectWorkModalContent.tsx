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
import { CheckInputChanged, InputChanged } from 'typings/inputs';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import useWorks from 'Work/useWorks';
import Work from 'Work/Work';
import {
  setWorkSelectionSort,
  useWorkSelectionOptions,
} from 'Work/workSelectionOptionsStore';
import SelectWorkRow from './SelectWorkRow';
import styles from './SelectWorkModalContent.module.css';

const columns = [
  {
    name: 'chapterNumber',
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
    label: () => translate('AirDate'),
    isVisible: true,
  },
];

export interface SelectedWork {
  id: number;
  works: Work[];
}

interface SelectWorkModalContentProps {
  selectedIds: number[] | string[];
  seriesId?: number;
  volumeNumbers?: number[];
  selectedDetails?: string;
  isSequential: boolean;
  modalTitle: string;
  onWorksSelect(selectedWorks: SelectedWork[]): unknown;
  onModalClose(): unknown;
}

function useSelectableWorks(
  seriesId: number | undefined,
  volumeNumbers: number[] = []
) {
  const isMultiVolume = volumeNumbers.length > 1;

  const result = useWorks({
    seriesId,
    volumeNumber: isMultiVolume ? undefined : volumeNumbers[0],
    isSelection: true,
  });

  const data = useMemo(() => {
    return isMultiVolume
      ? result.data.filter((e) => volumeNumbers.includes(e.volumeNumber))
      : result.data;
  }, [result.data, isMultiVolume, volumeNumbers]);

  return { ...result, data };
}

function SelectWorkModalContentInner(props: SelectWorkModalContentProps) {
  const {
    selectedIds,
    seriesId,
    volumeNumbers,
    selectedDetails,
    isSequential,
    modalTitle,
    onWorksSelect,
    onModalClose,
  } = props;

  const [filter, setFilter] = useState('');

  const { isFetching, isFetched, data, error } = useSelectableWorks(
    seriesId,
    volumeNumbers
  );
  const isMultiVolume = (volumeNumbers?.length ?? 0) > 1;

  const { sortKey, sortDirection } = useWorkSelectionOptions();

  const {
    allSelected,
    allUnselected,
    selectedCount: selectedWorksCount,
    getSelectedIds,
    selectAll,
    unselectAll,
  } = useSelect<Work>();

  const filterChapterNumber = parseInt(filter);
  const errorMessage = getErrorMessage(error, translate('EpisodesLoadError'));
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
      return a.volumeNumber - b.volumeNumber;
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

  const items = useMemo(() => {
    const { data: sorted } = clientSideFilterAndSort<Work>(data, {
      sortKey,
      sortDirection,
    });

    return isMultiVolume
      ? [...sorted].sort((a, b) => a.volumeNumber - b.volumeNumber)
      : sorted;
  }, [data, sortKey, sortDirection, isMultiVolume]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('SelectEpisodesModalTitle', { modalTitle })}
      </ModalHeader>

      <ModalBody
        className={styles.modalBody}
        scrollDirection={scrollDirections.NONE}
      >
        <TextInput
          className={styles.filterInput}
          placeholder={translate('FilterEpisodesPlaceholder')}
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
                {items.map((item) => {
                  return item.title.toLowerCase().includes(filter) ||
                    item.chapterNumber === filterChapterNumber ? (
                    <SelectWorkRow
                      key={item.id}
                      id={item.id}
                      volumeNumber={
                        isMultiVolume ? item.volumeNumber : undefined
                      }
                      chapterNumber={item.chapterNumber}
                      absoluteChapterNumber={item.absoluteChapterNumber}
                      title={item.title}
                      releaseDate={item.releaseDate}
                      isSequential={isSequential}
                      unverifiedSceneNumbering={item.unverifiedSceneNumbering}
                    />
                  ) : null;
                })}
              </TableBody>
            </Table>
          ) : null}

          {isFetched && !data.length
            ? translate('NoEpisodesFoundForSelectedSeason')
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
            {translate('SelectEpisodes')}
          </Button>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

function SelectWorkModalContent(props: SelectWorkModalContentProps) {
  const { data } = useSelectableWorks(props.seriesId, props.volumeNumbers);

  return (
    <SelectProvider items={data}>
      <SelectWorkModalContentInner {...props} />
    </SelectProvider>
  );
}

export default SelectWorkModalContent;
